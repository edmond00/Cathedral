using System.Collections.Generic;
using System.Linq;
using Cathedral.Game.Narrative;

namespace Cathedral.Game.Scene;

/// <summary>
/// Where a place keeps something holy in the open: a village's square, a corner of a temple quarter, the
/// heart of a sanctuary. The factory stands a worn stone there, and <see cref="ArtPlacement"/> puts in its
/// place an altar to something the region's books tell of a faith, or another piece of art where they
/// tell of none. Where nothing is known at all (no book, no world) the stone is what stands there: old,
/// smooth, and nobody can say what was cut in it.
/// </summary>
public static class ArtSites
{
    /// <summary>The stone at a site, with what lies at its foot, the senses it rewards and what each teaches.</summary>
    public static MonolithPointOfInterest Stone(SensoryProfile senses, List<ItemElement>? items, params (string Verb, string Mind)[] teaches)
        => new("Worn Stone",
               new() { items is { Count: > 0 }
                   ? "An old standing stone worn smooth by hands, candle-ends and small offerings left at its foot"
                   : "An old standing stone worn smooth by hands, whatever was cut in it long gone" },
               items, new[] { "worn", "still", "leaned-on" })
        {
            IsArtSite = true,
            Senses = senses,
            VerbModiMentis = teaches.ToDictionary(t => t.Verb, t => t.Mind),
        };
}
