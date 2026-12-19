using System;
using System.Collections.Generic;
using System.Linq;
using Cathedral.Game.Narrative;
using Cathedral.Game.Narrative.Reminescence;
using Cathedral.Game.Scene.GetUp;
using Cathedral.Game.Scene.Verbs;
using Cathedral.Fight.Generators;

namespace Cathedral.Game.Scene.Reminescence;

/// <summary>
/// Builds a single-area Scene representing one childhood reminescence: one card, <see cref="AreaName"/>,
/// whose picture is the memory's own figure (<see cref="MemoryArea"/>, keyed by the memory so each
/// has its own), holding the memory's fragments (<see cref="FragmentPointOfInterest"/>) and a
/// "myself" (<see cref="SelfPointOfInterest"/>) that is never shown: it is where the remembering is
/// done, and what the fragment last remembered holds the next memory's fragments through.
/// The only verb available is <see cref="RememberVerb"/>.
/// The scene's <see cref="Scene.Phase"/> is set to
/// <see cref="NarrationPhase.ChildhoodReminescence"/> so the rest of the pipeline opts
/// into the reminescence-specific behaviour (no critic, no noetic cost, ○ glyph,
/// auto-success).
/// </summary>
public sealed class ReminescenceSceneFactory : SceneFactory
{
    /// <summary>The card every memory stands on. Not the get-up's: the childhood is no place.</summary>
    public const string AreaName = "A Memory";

    /// <summary>The panel that holds it.</summary>
    public const string SectionName = "Childhood";

    /// <summary>
    /// The key of every memory's area: one for the whole childhood, so its picture, seeded from the
    /// key, is one picture, on which every memory grows the tree further.
    /// </summary>
    public const string MemoryKey = "memory";

    private readonly ReminescenceData _data;

    public ReminescenceSceneFactory(ReminescenceData data, string? sessionPath = null)
        : base(sessionPath)
    {
        _data = data ?? throw new ArgumentNullException(nameof(data));
    }

    protected override void BuildSections(Random rng, int locationId, Scene scene)
    {
        // A memory, not a place: what is said of it to the narrator is the memory's own lines, and
        // its picture is the childhood's one figure, drawn from its key and not from the get-up's
        // tree — the same for every memory, which only grows the tree on it.
        var area = new MemoryArea(
            displayName:           AreaName,
            contextDescription:    "remembering fragments of your childhood",
            transitionDescription: "drift back into the memory",
            descriptions:          new List<string>(_data.ContentLines),
            moods:                 new[] { "fuzzy", "fading", "half-remembered", "shimmering", "veiled", "hazy" })
        {
            StableKey = MemoryKey,
        };

        // Wire the fragments as PoIs, in an order drawn from the world's seed: the catalogue order
        // put the same fragment first in every run. The `rng` handed in is seeded from the location
        // id alone, so it would shuffle every world the same way. "Myself" is not shown: the first
        // memory's fragments stand on the card, and each later memory's hang from the fragment
        // remembered before it, located through this one.
        area.PointsOfInterest.Add(new SelfPointOfInterest("Myself, and what I was, coming back to me in pieces.", holding: "a memory"));

        var order = GameRng.For($"reminescence-order:{_data.Id}");
        foreach (var fragment in _data.Fragments.OrderBy(_ => order.Next()))
            area.PointsOfInterest.Add(new FragmentPointOfInterest(fragment));

        var section = new Section(SectionName, new List<string> { "the threshold of memory" },
            seed => new ArenaGenerator { Seed = seed });
        section.Areas.Add(area);
        scene.Sections.Add(section);
        RegisterAll(scene, section);

        scene.Phase                 = NarrationPhase.ChildhoodReminescence;
        scene.CurrentReminescenceId = _data.Id;

        Console.WriteLine($"ReminescenceSceneFactory: built scene for reminescence '{_data.Id}' with {_data.Fragments.Count} fragment(s): "
            + string.Join(", ", area.PointsOfInterest.OfType<FragmentPointOfInterest>().Select(p => $"'{p.DisplayName}'")));
    }

    /// <summary>
    /// Only the REMEMBER verb is enabled in a reminescence scene.
    /// </summary>
    protected override void AssignVerbs(Scene scene)
    {
        scene.Verbs.Add(new RememberVerb());
    }
}
