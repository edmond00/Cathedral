using System;
using System.Collections.Generic;
using System.Linq;
using Cathedral.Game.Npc;
using Cathedral.Game.Npc.Trade;
using Cathedral.Game.Narrative.Work;
using Cathedral.Game.Scene;
using Cathedral.Game.Scene.Verbs;

namespace Cathedral.Game.Narrative.Routines;

/// <summary>
/// Learns routines from one narration session. A routine is an entry point — an area, an hour and
/// what opens there — so the recorder does not follow the player's steps at all: it waits for the
/// moments that make one, and notes where and when the player stood.
///
/// <list type="bullet">
/// <item><b>Gather</b> — a successful gather, dig, mine, fish or cut-wood, on its source.</item>
/// <item><b>Buy / Sell</b> — a merchant agreeing to trade.</item>
/// <item><b>Work</b> — a master agreeing to take the player on.</item>
/// <item><b>Craft</b> — a USE won at a station the player may use.</item>
/// </list>
///
/// <para>Walking somewhere teaches nothing: a walk by known ways is free on the map, and the hours
/// once stood through in an area are a click away on its card. The recorder notes one more thing for
/// every routine, though: where the protagonist stood when the hour turned to the routine's
/// (<see cref="OnHourTurned"/>), which is where a routine played from another hour waits.</para>
///
/// <para><b>One rule decides whether anything is learned: <see cref="IsRecordable"/>.</b> Nothing is
/// learned where the player has no business standing — a private area — because a routine there
/// would be a standing invitation to trespass, walked with none of the risk.</para>
///
/// <para>A routine goes into the <see cref="MentalMap"/> of its location (the visit entered it), and
/// the same routine learned twice is kept once (<see cref="Routine.Signature"/>). There is no cap on
/// routines: the maps are what is limited, and a routine is forgotten with its map.</para>
/// </summary>
public class RoutineRecorder
{
    private readonly Protagonist _protagonist;
    private readonly int _locationId;
    private readonly string _locationName;

    /// <summary>Where the protagonist stood when the hour last turned this visit, and to what; null before it ever did.</summary>
    private Area? _hourTurnedIn;
    private TimePeriod _hourTurnedTo;

    public RoutineRecorder(Protagonist protagonist, int locationId, string locationName)
    {
        _protagonist  = protagonist;
        _locationId   = locationId;
        _locationName = locationName;
    }

    /// <summary>
    /// The hour has turned, the protagonist standing at <paramref name="pov"/>: a routine learned at
    /// this hour was waited for there.
    /// </summary>
    public void OnHourTurned(PoV pov)
    {
        _hourTurnedIn = pov.Where;
        _hourTurnedTo = pov.When;
    }

    /// <summary>
    /// Whether a routine may be learned — and walked — here: anywhere that is nobody's private room.
    ///
    /// <para>Deliberately <see cref="Area.IsPrivate"/> and not <see cref="PrivacyModel.IsTrespassing"/>.
    /// A householder may let the player stay the night (<c>Scene.ToleratedSections</c>), which makes
    /// standing there lawful for that visit — but a routine is walked on a later visit, where nobody
    /// has said any such thing.</para>
    /// </summary>
    public static bool IsRecordable(Area area) => !area.IsPrivate;

    /// <summary>
    /// <see cref="IsRecordable(Area)"/>, widened by one fact the scene keeps for good: a workshop whose
    /// master has given the player its use. That leave is saved, so unlike a night's lodging it is still
    /// true on the later visit a routine is walked on.
    /// </summary>
    public static bool IsRecordable(Scene.Scene scene, Area area)
        => !area.IsPrivate || scene.SectionOf(area) is { } s && scene.AuthorizedWorkshops.Contains(s.DisplayName);

    /// <summary>USE succeeded and the crafting menu is opening: the station is a routine worth keeping.</summary>
    public void OnCraftingOpened(Crafting.CraftingRequest request, Scene.Scene scene, PoV pov, PartyMember actor)
    {
        if (actor is not Protagonist) return;   // routines are the protagonist's
        var trade = actor.ModiMentis.OfType<Crafting.CraftingModusMentis>().FirstOrDefault(m => m.ModusMentisId == request.ModusMentisId);
        if (trade == null) return;
        var tool = request.ToolItemId != null && request.ToolItemId != trade.ToolItemId
            ? ItemRegistry.Instance.All.FirstOrDefault(i => i.ItemId == request.ToolItemId)
            : null;
        Record(new CraftRoutine
        {
            Name         = $"{trade.DisplayName} at {request.Station.DisplayName}",
            StationName  = request.Station.DisplayName,
            TradeId      = trade.ModusMentisId,
            TradeName    = trade.DisplayName,
            ToolItemId   = tool?.ItemId ?? "",
            ToolItemName = tool?.DisplayName ?? "",
        }, pov, IsRecordable(scene, pov.Where) && Crafting.CraftingAccess.MayUse(scene, pov, request.Station));
    }

    // ── The moments ───────────────────────────────────────────────────────────

    /// <summary>
    /// Called after a verb has SUCCEEDED and before its reports apply, so the item is still on its
    /// source. Learns a gathering routine when the verb takes something that grows back.
    /// </summary>
    public void OnVerbSucceeded(ParsedNarrativeAction action, Scene.Scene scene, PoV pov)
    {
        var verb   = action.Verb;
        var target = action.PreselectedOutcome.Target;

        PointOfInterest? source;
        ItemElement? item;
        switch (verb)
        {
            case GatherVerb when target is ItemElement element:
                item   = element;
                source = ItemPickup.FindHoldingPoI(pov, element);
                break;
            case ExtractionVerb extraction when target is PointOfInterest poi && extraction.Works(poi):
                source = poi;
                item   = extraction.YieldOf(poi);
                break;
            default:
                return;
        }

        // What play made is not in the next visit's scene, so a routine on it could never be walked.
        if (source == null || item == null || source.SpawnedDuringVisit || item.SpawnedDuringVisit) return;

        var tool = action.CombinedItem;
        Record(new GatherRoutine
        {
            VerbId              = verb.VerbId,
            SourceName          = source.DisplayName,
            ItemId              = item.Item.ItemId,
            ItemName            = item.Item.DisplayName,
            ToolItemId          = tool?.ItemId ?? "",
            ToolItemName        = tool?.DisplayName ?? "",
            Name                = GatherName(verb.DisplayName, item.Item.DisplayName, source.DisplayName),
        }, pov);
    }

    /// <summary>A merchant agreed to trade.</summary>
    public void OnTrade(PoV pov, NpcEntity npc, TradeMode mode)
    {
        var routine = Person(new TradeRoutine { Mode = mode }, npc,
            mode == TradeMode.Sell ? $"Sell to {npc.DisplayName}" : $"Buy from {npc.DisplayName}");
        // BuyCatalog is what the NPC sells — what the player BUYS — as in TradeMenuRenderer. Selling to
        // them there is no catalogue: they buy by material, whatever the player happens to carry.
        if (mode == TradeMode.Buy && npc.BuyCatalog is { } catalog)
            routine.Catalogue = catalog.Offers
                .Select(o => new TradeLine { Name = o.DisplayName, Price = o.UnitPrice })
                .ToList();
        if (mode == TradeMode.Sell && npc.Buying is { } buying)
        {
            routine.Materials = buying.Materials.ToList();
            routine.OwnLine   = buying.OwnLine;
        }
        Record(routine, pov);
    }

    /// <summary>A master agreed to take the player on.</summary>
    public void OnWork(PoV pov, NpcEntity npc, Job job)
        => Record(Person(new WorkRoutine { JobId = job.Id, JobTitle = job.Title }, npc,
                         $"Work as {job.Title} for {npc.DisplayName}"), pov);

    // ── Plumbing ──────────────────────────────────────────────────────────────

    /// <summary>
    /// "Gather Reindeer Moss at Reindeer Moss" says the item twice: a patch is often named for what
    /// grows on it. The source is named only when it says something the item does not.
    /// </summary>
    public static string GatherName(string verb, string item, string source)
        => SameThing(item, source) ? $"{verb} {item}" : $"{verb} {item} at {source}";

    /// <summary>Whether one name already contains the other ("Moss" / "Reindeer Moss").</summary>
    public static bool SameThing(string item, string source)
        => source.Contains(item, StringComparison.OrdinalIgnoreCase)
        || item.Contains(source, StringComparison.OrdinalIgnoreCase);

    private static T Person<T>(T routine, NpcEntity npc, string name) where T : NpcRoutine
    {
        routine.NpcId          = npc.PersistentId;
        routine.NpcName        = npc.DisplayName;
        routine.NpcDescription = npc.Combatant.PartyDescription;
        routine.Name           = name;
        return routine;
    }

    private void Record(Routine routine, PoV pov, bool? recordable = null)
    {
        if (!(recordable ?? IsRecordable(pov.Where)))
        {
            Console.WriteLine($"RoutineRecorder: not learning '{routine.Name}' — {pov.Where.DisplayName} is private");
            return;
        }

        routine.LocationId    = _locationId;
        routine.LocationName  = _locationName;
        routine.AreaName      = pov.Where.DisplayName;
        routine.Time          = pov.When;
        // Waited for where the hour turned; at the hour the visit opened at, nowhere.
        routine.WaitAreaName  = _hourTurnedIn != null && _hourTurnedTo == pov.When ? _hourTurnedIn.DisplayName : "";
        routine.RecordedOnDay = GameClock.Days;

        if (_protagonist.RecordRoutine(routine))
            Console.WriteLine($"RoutineRecorder: learned {routine.Category.CliId()} routine '{routine.Name}' " +
                              $"at {routine.AreaName} / {routine.Time}");
    }
}
