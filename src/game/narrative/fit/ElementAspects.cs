using System;
using System.Collections.Generic;
using System.Linq;
using Cathedral.Game.Npc;
using Cathedral.Game.Scene;
using static Cathedral.Game.Narrative.Fit.Aspect;

namespace Cathedral.Game.Narrative.Fit;

/// <summary>
/// What each thing in a place is about: one <see cref="AspectProfile"/> for every kind of point of
/// interest and of area, for every archetype of person and creature, and for every kind of item.
/// A mind's fit for looking at a thing, and half of its fit for acting on it, is read against this
/// (<see cref="Fit"/>).
///
/// <para><b>How a row is written</b> (the <c>fit-data</c> skill has the whole of it): two to four
/// aspects, the first at 3 — what the thing <i>is</i> before anything else — and a whole of 4 to 8.
/// A row says what the thing is about, never what could be done with it or who might like it.</para>
///
/// <para>Three tables, because three things are told apart by type: an <see cref="Element"/>
/// subclass (<see cref="Kinds"/>), an <see cref="NpcArchetype"/> subclass (<see cref="Archetypes"/>),
/// and an <see cref="ItemKind"/> (<see cref="OfItem"/>, which needs no row an item: what an item is
/// was already declared).</para>
/// </summary>
public static partial class ElementAspects
{
    private static readonly Lazy<ProfileTable<Element>> _kinds = new(BuildKinds);
    private static readonly Lazy<ProfileTable<NpcArchetype>> _archetypes = new(BuildArchetypes);

    private static ProfileTable<Element> BuildKinds()
    {
        var t = new ProfileTable<Element>();
        FillThings(t); FillSettledThings(t); FillOtherThings(t);
        FillAreas(t); FillSettledAreas(t); FillWildAreas(t);
        return t;
    }

    private static ProfileTable<NpcArchetype> BuildArchetypes()
    {
        var t = new ProfileTable<NpcArchetype>();
        FillPeople(t); FillBeasts(t); FillSmallLife(t);
        return t;
    }

    // Each implemented in its own file under data/. A part not yet written is no error here: the
    // fit audit names every kind left without a row.
    static partial void FillThings(ProfileTable<Element> t);
    static partial void FillSettledThings(ProfileTable<Element> t);
    static partial void FillOtherThings(ProfileTable<Element> t);
    static partial void FillAreas(ProfileTable<Element> t);
    static partial void FillSettledAreas(ProfileTable<Element> t);
    static partial void FillWildAreas(ProfileTable<Element> t);
    static partial void FillPeople(ProfileTable<NpcArchetype> t);
    static partial void FillBeasts(ProfileTable<NpcArchetype> t);
    static partial void FillSmallLife(ProfileTable<NpcArchetype> t);

    /// <summary>Points of interest and areas, by type.</summary>
    public static ProfileTable<Element> Kinds => _kinds.Value;

    /// <summary>People and creatures, by archetype type.</summary>
    public static ProfileTable<NpcArchetype> Archetypes => _archetypes.Value;

    /// <summary>
    /// Whether <paramref name="element"/> is a way: a neighbouring area, or what joins two areas (a
    /// door, a stair, a path, a climb). A view is a thing of the place it is seen from, not a way.
    /// </summary>
    public static bool IsWay(Element element)
        => element is Area or (Cathedral.Game.Scene.Building.ConnectorPointOfInterest and not LandscapePointOfInterest);

    /// <summary>
    /// What <paramref name="element"/> is about. Somebody is their archetype; somebody asleep is
    /// that and stillness; an item lying in a place is what the item is; everything else is its
    /// kind. A thing nobody has described is about nothing.
    /// </summary>
    public static AspectProfile Of(Element element) => element switch
    {
        IHasOwnAspects own                  => own.OwnAspects,
        SleepingNpcPointOfInterest sleeping => Of(sleeping.Sleeper).With((Stillness, 2)),
        SceneNpc npc                        => OfArchetype(npc.Entity.Archetype),
        ItemElement item                    => OfItem(item.Item),
        _                                   => Kinds.Find(element.GetType()) ?? AspectProfile.Empty,
    };

    /// <summary>What a person or creature of <paramref name="archetype"/> is about.</summary>
    public static AspectProfile OfArchetype(NpcArchetype archetype)
        => Archetypes.Find(archetype.GetType()) ?? AspectProfile.Empty;

    // ── Items ────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// What each kind of item is about. An item of several kinds is all of them, the weights added
    /// and capped (<see cref="OfItem"/>). Written here, by hand: one row a kind, and
    /// <c>--fit-audit</c> fails on a kind with none.
    /// </summary>
    private static readonly Dictionary<ItemKind, (Aspect, int)[]> _itemKinds = new()
    {
        [ItemKind.Mushroom]  = new[] { (Fungi, 3), (Food, 1) },
        [ItemKind.Herb]      = new[] { (Plants, 3), (Remedy, 2) },
        [ItemKind.Flower]    = new[] { (Plants, 2), (Beauty, 2) },
        [ItemKind.Plant]     = new[] { (Plants, 3) },
        [ItemKind.Berry]     = new[] { (Plants, 2), (Food, 2) },
        [ItemKind.Fruit]     = new[] { (Food, 2), (Plants, 1), (Farming, 1) },
        [ItemKind.Nut]       = new[] { (Food, 2), (Trees, 2) },
        [ItemKind.Vegetable] = new[] { (Food, 2), (Farming, 2) },
        [ItemKind.Grain]     = new[] { (Farming, 3), (Food, 1) },
        [ItemKind.Seed]      = new[] { (Farming, 2), (Plants, 2) },
        [ItemKind.Fodder]    = new[] { (Livestock, 3), (Farming, 1) },
        [ItemKind.Egg]       = new[] { (Birds, 2), (Food, 2) },
        [ItemKind.Honey]     = new[] { (Food, 2), (Vermin, 1) },
        [ItemKind.Fish]      = new[] { (Fish, 3), (Food, 1) },
        [ItemKind.Shellfish] = new[] { (Fish, 2), (Sea, 2), (Food, 1) },
        [ItemKind.Meat]      = new[] { (Food, 3), (Beasts, 1) },
        [ItemKind.Dairy]     = new[] { (Food, 2), (Livestock, 2) },
        [ItemKind.Hide]      = new[] { (Hide, 3), (Beasts, 1) },
        [ItemKind.Bone]      = new[] { (Death, 2), (Body, 2) },
        [ItemKind.Ivory]     = new[] { (Wealth, 2), (Beasts, 2) },
        [ItemKind.Feather]   = new[] { (Birds, 3) },
        [ItemKind.Food]      = new[] { (Food, 3) },
        [ItemKind.Bread]     = new[] { (Food, 3), (Farming, 1) },
        [ItemKind.Drink]     = new[] { (Drink, 3) },
        [ItemKind.Liquor]    = new[] { (Drink, 3) },
        [ItemKind.Remedy]    = new[] { (Remedy, 3) },
        [ItemKind.Tool]      = new[] { (Craft, 3) },
        [ItemKind.Weapon]    = new[] { (War, 3) },
        [ItemKind.Blade]     = new[] { (Metal, 2), (War, 1) },
        [ItemKind.Axe]       = new[] { (Wood, 2), (Might, 1) },
        [ItemKind.Spear]     = new[] { (Hunt, 2), (War, 1) },
        [ItemKind.Bow]       = new[] { (Hunt, 3), (War, 1) },
        [ItemKind.Bludgeon]  = new[] { (Might, 2), (War, 1) },
        [ItemKind.Shield]    = new[] { (War, 3) },
        [ItemKind.Armour]    = new[] { (War, 3), (Metal, 1) },
        [ItemKind.Garment]   = new[] { (Cloth, 3) },
        [ItemKind.Vessel]    = new[] { (Stores, 3) },
        [ItemKind.Light]     = new[] { (Fire, 3), (Dark, 1) },
        [ItemKind.Writing]   = new[] { (Letters, 3) },
        [ItemKind.Book]      = new[] { (Letters, 3), (Past, 1) },
        [ItemKind.Ore]       = new[] { (Metal, 3), (Stone, 1) },
        [ItemKind.Metal]     = new[] { (Metal, 3), (Craft, 1) },
        [ItemKind.Stone]     = new[] { (Stone, 3) },
        [ItemKind.Gem]       = new[] { (Wealth, 3), (Stone, 1), (Beauty, 1) },
        [ItemKind.Wood]      = new[] { (Wood, 3) },
        [ItemKind.Fuel]      = new[] { (Fire, 2), (Wood, 1) },
        [ItemKind.Fibre]     = new[] { (Cloth, 3) },
        [ItemKind.Cloth]     = new[] { (Cloth, 3) },
        [ItemKind.Holy]      = new[] { (Sacred, 3) },
        [ItemKind.Relic]     = new[] { (Past, 3), (Sacred, 2) },
        [ItemKind.Valuable]  = new[] { (Wealth, 3) },
        [ItemKind.Flotsam]   = new[] { (Sea, 2), (Past, 1) },
    };

    /// <summary>The item kinds with a row, for the audit.</summary>
    public static IReadOnlyCollection<ItemKind> DescribedItemKinds => _itemKinds.Keys;

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, AspectProfile> _itemProfiles = new();

    /// <summary>
    /// What <paramref name="item"/> is about: its kinds' rows added together, each aspect capped at
    /// 3, the four heaviest kept. An item of no kind is about nothing.
    /// </summary>
    public static AspectProfile OfItem(Item item) => _itemProfiles.GetOrAdd(item.GetType(), _ =>
    {
        var sum = new Dictionary<Aspect, int>();
        foreach (var kind in item.Kinds)
            if (_itemKinds.TryGetValue(kind, out var row))
                foreach (var (aspect, weight) in row)
                    sum[aspect] = Math.Min(3, sum.GetValueOrDefault(aspect) + weight);
        return new AspectProfile(sum.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key)
                                    .Take(4).Select(kv => (kv.Key, kv.Value)));
    });
}
