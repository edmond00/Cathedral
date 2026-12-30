using System;
using System.Collections.Generic;
using System.Linq;
using Cathedral.Game.History;

namespace Cathedral.Game.Scene;

/// <summary>
/// Lays art over a finished settled scene: in each area that would hold some, none to two pieces,
/// each showing a subject its region's books tell (<see cref="ArtKnowledge"/>), in a medium that suits
/// the area and may show it (<see cref="ArtMedia.Shows"/>). A region no book reached has no art, and
/// neither has a place with no world behind it (the audits that build scenes alone).
///
/// <para>Added to what the factory placed, never in its place, so a place is a little richer and
/// nothing it had is lost. Its own generator, seeded from the location, so the factory's draws are
/// the ones they always were and the same place has the same art on every visit. Two pieces of one
/// scene never show the same subject.</para>
///
/// <para><b>One exception stands in a thing's place</b>: the stone a factory put at an art site
/// (<see cref="ArtSites"/>: a village's square, the steps of a temple). It is settled before any area:
/// an altar where the region's books tell anything of a faith, else another medium of the open air, else
/// the stone stays.</para>
/// </summary>
public static class ArtPlacement
{
    /// <summary>The share of the areas that may hold art that hold none, one, or two pieces.</summary>
    public const double NoneShare = 0.45, OneShare = 0.40;

    /// <summary>What kind of area holds what art: the media it takes, by weight, and whether it is a grand one.</summary>
    private sealed record Rule(Type[] Areas, (ArtMedium Medium, int Weight)[] Media, double Chance = 1, bool Grand = false);

    private static readonly Rule[] Rules =
    {
        // Seats of power: halls, galleries, chambers of state.
        new(new[] { typeof(HallArea), typeof(GalleryArea) },
            new[] { (ArtMedium.Fresco, 3), (ArtMedium.Tapestry, 3), (ArtMedium.Painting, 3), (ArtMedium.MarbleSculpture, 2) }, Grand: true),
        new(new[] { typeof(SolarArea), typeof(ChanceryArea), typeof(CountinghouseArea), typeof(RefectoryArea), typeof(ChamberArea) },
            new[] { (ArtMedium.Painting, 3), (ArtMedium.Tapestry, 2), (ArtMedium.Fresco, 2), (ArtMedium.InkDrawing, 1) }),
        new(new[] { typeof(CorridorArea) },
            new[] { (ArtMedium.Tapestry, 2), (ArtMedium.Painting, 2), (ArtMedium.Fresco, 1) }, Chance: 0.3),

        // Holy places.
        new(new[] { typeof(ChapelArea), typeof(SanctumArea) },
            new[] { (ArtMedium.StainedGlass, 3), (ArtMedium.Fresco, 3), (ArtMedium.Painting, 2), (ArtMedium.MarbleSculpture, 2) }, Grand: true),
        new(new[] { typeof(CloisterArea) },
            new[] { (ArtMedium.Fresco, 3), (ArtMedium.BasRelief, 2), (ArtMedium.Mosaic, 2), (ArtMedium.StoneSculpture, 1) }),
        new(new[] { typeof(CryptArea) },
            new[] { (ArtMedium.MarbleSculpture, 3), (ArtMedium.Fresco, 2), (ArtMedium.BasRelief, 2) }),

        // Learning: libraries, scriptoria, schools.
        new(new[] { typeof(LibraryArea), typeof(ScriptoriumArea), typeof(ArchiveArea), typeof(ClassroomArea), typeof(LectureArea), typeof(ObservatoryArea) },
            new[] { (ArtMedium.InkDrawing, 3), (ArtMedium.Print, 2), (ArtMedium.Painting, 1) }),

        // Where townsfolk sit: taverns, and the rooms of houses now and then.
        new(new[] { typeof(AlehouseArea), typeof(TeahouseArea) },
            new[] { (ArtMedium.Print, 3), (ArtMedium.InkDrawing, 1), (ArtMedium.Painting, 1) }),
        new(new[] { typeof(RoomArea) },
            new[] { (ArtMedium.Print, 2), (ArtMedium.Painting, 1), (ArtMedium.InkDrawing, 1) }, Chance: 0.08),

        // The open air of towns: squares and markets, courts and gardens, gates and walls.
        new(new[] { typeof(SquareArea), typeof(MarketArea) },
            new[] { (ArtMedium.BronzeSculpture, 3), (ArtMedium.StoneSculpture, 3), (ArtMedium.Mosaic, 1), (ArtMedium.BasRelief, 1), (ArtMedium.Altar, 1) }, Grand: true),
        new(new[] { typeof(CourtyardArea), typeof(ParadeArea), typeof(GardenArea), typeof(GreenArea), typeof(WalkArea), typeof(TerraceArea) },
            new[] { (ArtMedium.StoneSculpture, 3), (ArtMedium.BronzeSculpture, 2), (ArtMedium.Mosaic, 1), (ArtMedium.Altar, 1) }),
        new(new[] { typeof(GatefrontArea), typeof(GatewayArea), typeof(GatehouseArea), typeof(WallfootArea) },
            new[] { (ArtMedium.BasRelief, 3), (ArtMedium.StoneSculpture, 1), (ArtMedium.Mosaic, 1) }),
        new(new[] { typeof(StreetArea), typeof(LaneArea), typeof(QuayArea), typeof(FishmarketArea) },
            new[] { (ArtMedium.BasRelief, 1), (ArtMedium.StoneSculpture, 1), (ArtMedium.Mosaic, 1), (ArtMedium.Print, 1), (ArtMedium.Altar, 1) }, Chance: 0.1),
    };

    /// <summary>A ruin: whatever area, what is left in it is stone, tile and a wall's paint.</summary>
    private static readonly Rule RuinRule = new(Array.Empty<Type>(),
        new[] { (ArtMedium.BasRelief, 3), (ArtMedium.Mosaic, 3), (ArtMedium.StoneSculpture, 2), (ArtMedium.Fresco, 2), (ArtMedium.MarbleSculpture, 1), (ArtMedium.Altar, 1) });

    /// <summary>An art site: an altar, and only where no faith is known the other media of the open air.</summary>
    private static readonly Rule SiteAltar = new(Array.Empty<Type>(), new[] { (ArtMedium.Altar, 1) }, Grand: true);
    private static readonly Rule SiteOther = new(Array.Empty<Type>(),
        new[] { (ArtMedium.StoneSculpture, 3), (ArtMedium.BronzeSculpture, 3), (ArtMedium.Mosaic, 1), (ArtMedium.BasRelief, 1) }, Grand: true);

    private static Random ArtRandom(int locationId) => new(unchecked(locationId * 0x2545F491 + 0x7A3D));

    public static void Place(Scene scene, int locationId, bool weathered)
    {
        var world = WorldSites.History;
        int region = WorldSites.RegionAt(locationId);
        if (world == null || region < 0) return;
        var known = ArtKnowledge.InRegion(world, region);
        if (known.Count == 0) return;

        var rng = ArtRandom(locationId);
        var shown = new HashSet<string>(StringComparer.Ordinal);
        SettleSites(scene, world, known, shown, locationId, weathered);
        foreach (var area in scene.AllAreas.ToList())
        {
            // Two draws an area whatever it holds, so one area's art never moves another's.
            double draw = rng.NextDouble();
            int pick = rng.Next(1 << 24);

            var rule = weathered ? RuinRule : Rules.FirstOrDefault(r => r.Areas.Any(t => t.IsInstanceOfType(area)));
            if (rule == null) continue;
            double scaled = draw / rule.Chance;
            int count = scaled < NoneShare ? 0 : scaled < NoneShare + OneShare ? 1 : scaled < 1 ? 2 : 0;
            for (int i = 0; i < count; i++)
            {
                var piece = Make(world, known, rule, shown, new Random(unchecked(pick * 31 + i)), weathered);
                if (piece == null) break;
                area.PointsOfInterest.Add(piece);
                piece.Register(scene);
            }
        }
    }

    /// <summary>
    /// Every art site of the scene given its piece, on a generator of its own. The piece takes what lay
    /// at the stone's foot; an altar keeps what the stone smelt of and taught as well, since those are a
    /// holy place's.
    /// </summary>
    private static void SettleSites(Scene scene, WorldHistory world, IReadOnlyList<KnownSubject> known,
                                    HashSet<string> shown, int locationId, bool weathered)
    {
        var rng = ArtRandom(unchecked(locationId * 31 + 5));
        foreach (var area in scene.AllAreas.ToList())
            for (int i = 0; i < area.PointsOfInterest.Count; i++)
            {
                if (area.PointsOfInterest[i] is not { IsArtSite: true } stone) continue;
                var pick = new Random(rng.Next());
                var piece = Make(world, known, SiteAltar, shown, pick, weathered) ?? Make(world, known, SiteOther, shown, pick, weathered);
                if (piece == null) continue;
                piece.Items.AddRange(stone.Items);
                if (piece is AltarPointOfInterest)
                {
                    piece.Senses = stone.Senses;
                    piece.VerbModiMentis = stone.VerbModiMentis;
                }
                scene.Elements.Remove(stone.Id);
                area.PointsOfInterest[i] = piece;
                piece.Register(scene);
            }
    }

    /// <summary>One piece: a medium of the rule, a subject it may show and no piece here shows yet, the depiction its book's stance picks.</summary>
    private static ArtPiecePointOfInterest? Make(WorldHistory world, IReadOnlyList<KnownSubject> known, Rule rule,
                                                 HashSet<string> shown, Random rng, bool weathered)
    {
        // Only the media something known here may stand in: no altar where no faith is known.
        var media = rule.Media.Where(m => known.Any(k => !shown.Contains(k.Key) && ArtMedia.Shows(m.Medium, k))).ToList();
        if (media.Count == 0) return null;
        int x = rng.Next(media.Sum(m => m.Weight));
        var medium = media[0].Medium;
        foreach (var (m, w) in media)
        {
            if (x < w) { medium = m; break; }
            x -= w;
        }

        // Events three times as often as the people and places in them: art shows what happened.
        var pool = known.Where(k => !shown.Contains(k.Key) && ArtMedia.Shows(medium, k)).ToList();
        var events = pool.Where(k => k.Subject is HistoricEvent).ToList();
        var entities = pool.Where(k => k.Subject is not HistoricEvent).ToList();
        var from = events.Count > 0 && (entities.Count == 0 || rng.Next(4) > 0) ? events : entities;
        var subject = from[rng.Next(from.Count)];
        shown.Add(subject.Key);

        var depiction = Iconography.Choose(subject.Subject, world, subject.Stance, rng.Next());
        return ArtMedia.Make(medium, world, subject, depiction, rule.Grand, weathered);
    }
}
