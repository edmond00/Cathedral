using System;
using System.Collections.Generic;
using System.Linq;

namespace Cathedral.Game.History;

/// <summary>
/// How a generated subject is shown, when nobody wrote it by hand: per kind, a few scenes for each
/// stance, filled from the subject's own fields ({a} the one it is about or who came out ahead, {b}
/// the other side, {t} its title, {p} where), and a detail of the image's making drawn for the stance.
/// Every draw is from the subject's key, so a subject is always shown the same way and two subjects
/// of one kind seldom are.
/// </summary>
public static class IconographyTemplates
{
    /// <summary>The depictions of <paramref name="subject"/>: one for each stance, two for the plain one.</summary>
    public static List<Depiction> Make(object subject, string key)
    {
        var kind = Iconography.KindOf(subject);
        var (a, b, p) = Slots(subject);
        string t = Iconography.TitleOf(subject);
        var rng = new Random(unchecked((int)Iconography.Hash("iconography|" + key)));
        var result = new List<Depiction>();
        foreach (var stance in new[] { Stance.Praise, Stance.Blame, Stance.Grief, Stance.Scorn, Stance.Neutral, Stance.Neutral })
        {
            var scenes = Scenes(kind, stance);
            string scene = Fill(scenes[rng.Next(scenes.Length)], a, b, t, p);
            var details = Details[stance];
            string detail = details[rng.Next(details.Length)];
            var d = new Depiction(stance, $"{scene}, {detail}");
            if (!result.Contains(d)) result.Add(d);
        }
        return result;
    }

    private static string Fill(string s, string a, string b, string t, string p)
        => s.Replace("{a}", a).Replace("{b}", b).Replace("{t}", t).Replace("{p}", p);

    /// <summary>Who it is about (or who came out ahead), who else, and where, as the subject's own fields say.</summary>
    private static (string A, string B, string P) Slots(object subject)
    {
        static string N(HistoricInfo? i, string none) => i == null ? none : i is HistoricFigure f ? f.FullName : i.Name;
        return subject switch
        {
            BattleEvent x           => (N(x.Victor, "the victors"), N(x.Loser, "their enemies"), x.Place?.Name ?? "the field"),
            WarStartedEvent x       => (N(x.War.Attackers.FirstOrDefault(), "the attackers"), N(x.War.Defenders.FirstOrDefault(), "the defenders"), "the border"),
            WarEndedEvent x         => x.War.Outcome == WarOutcome.DefenderWon
                ? (N(x.War.Defenders.FirstOrDefault(), "the defenders"), N(x.War.Attackers.FirstOrDefault(), "the attackers"), "the peace-table")
                : (N(x.War.Attackers.FirstOrDefault(), "the attackers"), N(x.War.Defenders.FirstOrDefault(), "the defenders"), "the peace-table"),
            War x                   => (N(x.Attackers.FirstOrDefault(), "the attackers"), N(x.Defenders.FirstOrDefault(), "the defenders"), "the border"),
            DeathEvent x            => (x.Figure.FullName, N(x.Killer, "death"), "a bed of state"),
            AccessionEvent x        => (x.Figure.FullName, x.Office.Name, "the throne"),
            BirthEvent x            => (x.Figure.FullName, x.Figure.Parents.FirstOrDefault()?.FullName ?? "a mother", "a lying-in chamber"),
            MarriageEvent x         => (x.A.FullName, x.B.FullName, "a doorway hung with garlands"),
            FactionFoundedEvent x   => (x.Faction.Name, N(x.Faction.Founder, "its first lord"), "a hill"),
            PlaceFoundedEvent x     => (x.Place.Name, N(x.By, "its builders"), x.Place.Name),
            ReligionFoundedEvent x  => (x.Religion.Name, N(x.Religion.Founder, "a prophet"), "a high place"),
            FactionDissolvedEvent x => (x.Faction.Name, N(x.AbsorbedBy, "time"), "its last gate"),
            RealmSplitEvent x       => (x.Breakaway.Name, x.From.Name, "a broken crown"),
            TerritoryEvent x        => (x.Gainer.Name, N(x.Loser, "no one"), Names.List(x.RegionNames)),
            ImperialEvent x         => (N(x.Agent, "the empire"), x.World.Name, x.World.Name),
            ExpeditionArrivedEvent x => (x.Expedition.Name, N(x.Expedition.Leader, "its captain"), x.Expedition.Landing?.Name ?? "the shore"),
            ReligiousChangeEvent x  => (x.Faction.Name, x.Religion.Name, "an altar"),
            FaithPresenceEvent x    => (x.Religion.Name, "its keepers", "a shuttered room"),
            OrganisationEvent x     => (x.Organisation.Name, "its masters", "its hall"),
            PlaceRuinedEvent x      => (x.Place.Name, "time", x.Place.Name),
            ChronicleEvent x        => (x.Involved.FirstOrDefault()?.Name ?? "the people", "the sky", x.Involved.OfType<Place>().FirstOrDefault()?.Name ?? "the land"),
            HistoricFigure x        => (x.FullName, x.Affiliation?.Name ?? "their people", "a niche"),
            Realm x                 => (x.Name, x.Ruler?.FullName ?? "its rulers", "its walls"),
            Religion x              => (x.Name, x.Founder?.FullName ?? "its first teacher", "a sanctuary"),
            Place x                 => (x.Name, x.Builder?.Name ?? "its builders", x.Name),
            HistoricInfo x          => (x.Name, "its people", "its hall"),
            _                       => ("someone", "someone else", "somewhere"),
        };
    }

    private static readonly Dictionary<Stance, string[]> Details = new()
    {
        [Stance.Praise]  = new[] { "on a ground of beaten gold", "under a sky of laurel and trumpets", "the figures crowned with light", "a choir of small figures cheering at the edge" },
        [Stance.Blame]   = new[] { "the guilty drawn dark and small", "a serpent coiled at the feet of the wrongdoer", "the faces of the guilty scratched by later hands", "every guilty hand painted red" },
        [Stance.Grief]   = new[] { "on an ash-grey ground", "a weeping figure at the margin", "the colours let fade on purpose", "rain drawn in long thin strokes over everything" },
        [Stance.Scorn]   = new[] { "the figures made grotesque, with asses' ears", "the scene set upside down", "the great made small and fat", "a jester laughing in the corner" },
        [Stance.Neutral] = new[] { "the names written beneath each figure", "plainly, as a record", "a border of the arms of the houses concerned", "the date set in the corner" },
    };

    private static string[] Scenes(SubjectKind kind, Stance s) => (kind, s) switch
    {
        (SubjectKind.Battle, Stance.Praise)  => new[] { "the host of {a} breaking the line of {b} at {p}, banners high", "{a} riding over the fallen of {b} at {p}" },
        (SubjectKind.Battle, Stance.Blame)   => new[] { "{a} cutting down the unarmed at {p} while {b} kneel" },
        (SubjectKind.Battle, Stance.Grief)   => new[] { "the dead of {b} laid in rows at {p}, their women searching among them" },
        (SubjectKind.Battle, Stance.Scorn)   => new[] { "the captains of {b} fleeing {p} on donkeys" },
        (SubjectKind.Battle, Stance.Neutral) => new[] { "two hosts meeting at {p}, spears crossed, {a} on the left and {b} on the right", "the field of {p} seen from above, the companies drawn as blocks" },

        (SubjectKind.War, Stance.Praise)  => new[] { "{a} receiving the keys of {b} on a carpet of shields" },
        (SubjectKind.War, Stance.Blame)   => new[] { "{a} setting torches to the barns of {b}" },
        (SubjectKind.War, Stance.Grief)   => new[] { "a road lined with burnt villages between {a} and {b}" },
        (SubjectKind.War, Stance.Scorn)   => new[] { "the lords of {b} quarrelling over a map while {a} walk in" },
        (SubjectKind.War, Stance.Neutral) => new[] { "{a} and {b} facing each other across {p}, their arms painted above them", "the treaty of {t} signed on a drum" },

        (SubjectKind.Death, Stance.Praise)  => new[] { "{a} rising from the bier toward a crowd of the blessed" },
        (SubjectKind.Death, Stance.Blame)   => new[] { "{b} pouring something into the cup of {a}" },
        (SubjectKind.Death, Stance.Grief)   => new[] { "{a} laid on {p}, mourners covering their faces", "the body of {a} carried under a black canopy" },
        (SubjectKind.Death, Stance.Scorn)   => new[] { "{a} choking on a feast, the guests laughing" },
        (SubjectKind.Death, Stance.Neutral) => new[] { "{a} lying in state, hands folded on a sword", "the tomb of {a}, the effigy staring upward" },

        (SubjectKind.Crowning, Stance.Praise)  => new[] { "{a} enthroned, the people of {b} bowing in rings around", "a crown lowered onto {a} by hands from the clouds" },
        (SubjectKind.Crowning, Stance.Blame)   => new[] { "{a} taking the crown of {b} from a dead man's head" },
        (SubjectKind.Crowning, Stance.Grief)   => new[] { "{a} crowned in a hall half empty, black cloth on the pillars" },
        (SubjectKind.Crowning, Stance.Scorn)   => new[] { "{a} wearing a crown too large, slipped over the eyes" },
        (SubjectKind.Crowning, Stance.Neutral) => new[] { "{a} seated on {p}, the arms of {b} above", "{a} holding the rod and the orb of {b}" },

        (SubjectKind.Birth, Stance.Praise)  => new[] { "the infant {a} held up to a rising sun" },
        (SubjectKind.Birth, Stance.Blame)   => new[] { "the infant {a} handed away from {b} in the night" },
        (SubjectKind.Birth, Stance.Grief)   => new[] { "{b} weak in {p}, the infant {a} in a nurse's arms" },
        (SubjectKind.Birth, Stance.Scorn)   => new[] { "the infant {a} with an old man's face" },
        (SubjectKind.Birth, Stance.Neutral) => new[] { "{b} in {p}, the infant {a} washed in a basin", "the infant {a} in a cradle, gifts set round it" },

        (SubjectKind.Wedding, Stance.Praise)  => new[] { "{a} and {b} joining hands under {p}" },
        (SubjectKind.Wedding, Stance.Blame)   => new[] { "{b} led to {a} in chains of flowers" },
        (SubjectKind.Wedding, Stance.Grief)   => new[] { "{a} and {b} wed beside an empty chair" },
        (SubjectKind.Wedding, Stance.Scorn)   => new[] { "{a} and {b} back to back, each counting coins" },
        (SubjectKind.Wedding, Stance.Neutral) => new[] { "{a} and {b} side by side, a priest between them", "the marriage feast of {a} and {b}" },

        (SubjectKind.Founding, Stance.Praise)  => new[] { "{b} laying the first stone of {a} as light pours down", "{b} driving a spear into {p}, {a} rising behind" },
        (SubjectKind.Founding, Stance.Blame)   => new[] { "{b} building {a} on the bones of those who were there first" },
        (SubjectKind.Founding, Stance.Grief)   => new[] { "the founding of {a}, the old huts burning in the corner" },
        (SubjectKind.Founding, Stance.Scorn)   => new[] { "{b} founding {a} on a pile of dung" },
        (SubjectKind.Founding, Stance.Neutral) => new[] { "{b} with a plan of {a} unrolled", "the walls of {a} going up, masons on the scaffolds" },

        (SubjectKind.Fall, Stance.Praise)  => new[] { "the last gate of {a} thrown open to {b}, the people cheering" },
        (SubjectKind.Fall, Stance.Blame)   => new[] { "{b} tearing the banner of {a} in two" },
        (SubjectKind.Fall, Stance.Grief)   => new[] { "the last lord of {a} walking out of {p} alone" },
        (SubjectKind.Fall, Stance.Scorn)   => new[] { "the throne of {a} carried off by rats" },
        (SubjectKind.Fall, Stance.Neutral) => new[] { "the arms of {a} turned upside down", "{a} handing its seals to {b}" },

        (SubjectKind.Conquest, Stance.Praise)  => new[] { "{a} welcomed into {p} with palms" },
        (SubjectKind.Conquest, Stance.Blame)   => new[] { "{a} driving the people of {p} from their fields" },
        (SubjectKind.Conquest, Stance.Grief)   => new[] { "the people of {p} watching new banners raised over their roofs" },
        (SubjectKind.Conquest, Stance.Scorn)   => new[] { "{b} giving {p} away for a pair of boots" },
        (SubjectKind.Conquest, Stance.Neutral) => new[] { "a map of {p} with the colour of {a} spreading over it", "{a} setting boundary stones across {p}" },

        (SubjectKind.Faith, Stance.Praise)  => new[] { "the faithful of {a} kneeling as {b} shines over them", "a sunburst over {p}, the first of {a} in its rays" },
        (SubjectKind.Faith, Stance.Blame)   => new[] { "{a} bowing to a false light over {p}" },
        (SubjectKind.Faith, Stance.Grief)   => new[] { "the old shrines of {p} left empty as {a} turns away" },
        (SubjectKind.Faith, Stance.Scorn)   => new[] { "the priests of {a} as fat geese around an empty altar" },
        (SubjectKind.Faith, Stance.Neutral) => new[] { "{a} at {p}, a priest raising his hands", "the sign of {a} set in a ring of its saints" },

        (SubjectKind.Persecution, Stance.Praise)  => new[] { "the books of {b} burnt in a square while the crowd looks on in approval" },
        (SubjectKind.Persecution, Stance.Blame)   => new[] { "{a} dragging the keepers of {b} from {p}" },
        (SubjectKind.Persecution, Stance.Grief)   => new[] { "a mother teaching {b} in whispers in {p}" },
        (SubjectKind.Persecution, Stance.Scorn)   => new[] { "the faithful of {b} hiding under a table" },
        (SubjectKind.Persecution, Stance.Neutral) => new[] { "the sign of {b} scraped from a wall", "a closed door with a red thread on its latch" },

        (SubjectKind.Voyage, Stance.Praise)  => new[] { "{a} coming down a column of water out of the sky, {b} at the prow" },
        (SubjectKind.Voyage, Stance.Blame)   => new[] { "{b} stepping ashore at {p} over the heads of kneeling natives" },
        (SubjectKind.Voyage, Stance.Grief)   => new[] { "{a} at {p}, the strangers coughing sickness onto the crowd" },
        (SubjectKind.Voyage, Stance.Scorn)   => new[] { "{b} seasick at the rail of {a}" },
        (SubjectKind.Voyage, Stance.Neutral) => new[] { "the iron hull of {a} at {p}, {b} unrolling a chart", "{a} riding the vortex, the sea drawn as a spiral" },

        (SubjectKind.Ruin, Stance.Praise)  => new[] { "the walls of {a} falling as a judgment, a hand in the clouds pushing" },
        (SubjectKind.Ruin, Stance.Blame)   => new[] { "looters carrying the beams of {a} away" },
        (SubjectKind.Ruin, Stance.Grief)   => new[] { "{a} roofless, grass in its hall", "an old man sitting in the doorway of {a}" },
        (SubjectKind.Ruin, Stance.Scorn)   => new[] { "goats grazing in the throne room of {a}" },
        (SubjectKind.Ruin, Stance.Neutral) => new[] { "{a} as it stood, and beside it as it stands", "the broken gate of {a}" },

        (SubjectKind.Calamity, Stance.Praise)  => new[] { "{t}, the saved led out by a spirit, the wicked left behind" },
        (SubjectKind.Calamity, Stance.Blame)   => new[] { "{t}, a crowned figure feasting while it happens" },
        (SubjectKind.Calamity, Stance.Grief)   => new[] { "{t}, the people of {p} lifting their hands to {b}", "{t}, a child alone in an empty street" },
        (SubjectKind.Calamity, Stance.Scorn)   => new[] { "{t}, the elders arguing about it in a tub" },
        (SubjectKind.Calamity, Stance.Neutral) => new[] { "{t}, set out in a row of small scenes", "{t}, with {p} at its centre" },

        (SubjectKind.Person, Stance.Praise)  => new[] { "{a} standing larger than the people of {b} around them", "{a} with a hand raised in blessing" },
        (SubjectKind.Person, Stance.Blame)   => new[] { "{a} with a second face behind the first" },
        (SubjectKind.Person, Stance.Grief)   => new[] { "{a} with bowed head, a candle at each side" },
        (SubjectKind.Person, Stance.Scorn)   => new[] { "{a} riding backwards on a mule" },
        (SubjectKind.Person, Stance.Neutral) => new[] { "{a} standing in {p}, the arms of {b} at their feet", "{a} seated, holding what they were known for" },

        (SubjectKind.Realm, Stance.Praise)  => new[] { "{a} as a crowned woman sheltering her people under her cloak" },
        (SubjectKind.Realm, Stance.Blame)   => new[] { "{a} as a wolf with a crown, eating its own lambs" },
        (SubjectKind.Realm, Stance.Grief)   => new[] { "{a} as a widow before {p}" },
        (SubjectKind.Realm, Stance.Scorn)   => new[] { "{a} as a lord too fat for his horse" },
        (SubjectKind.Realm, Stance.Neutral) => new[] { "the arms of {a} held up by two beasts", "a map of {a}, its towns drawn as little towers" },

        (SubjectKind.Order, Stance.Praise)  => new[] { "the brothers of {a} at work, a light on each brow" },
        (SubjectKind.Order, Stance.Blame)   => new[] { "the masters of {a} counting money in the dark" },
        (SubjectKind.Order, Stance.Grief)   => new[] { "the empty benches of {a}" },
        (SubjectKind.Order, Stance.Scorn)   => new[] { "the masters of {a} as fat cats in hoods" },
        (SubjectKind.Order, Stance.Neutral) => new[] { "the arms of {a} over a door", "the members of {a} in rows, the eldest seated" },

        (SubjectKind.Place, Stance.Praise)  => new[] { "{a} shining on its hill, the roads leading to it" },
        (SubjectKind.Place, Stance.Blame)   => new[] { "{a} with its gates shut on beggars" },
        (SubjectKind.Place, Stance.Grief)   => new[] { "{a} under a dark sky, its towers bending" },
        (SubjectKind.Place, Stance.Scorn)   => new[] { "{a} drawn as a pigsty" },
        (SubjectKind.Place, Stance.Neutral) => new[] { "{a} seen from the road, every roof counted", "a plan of {a}, its gates named" },

        _ => new[] { "{t}" },
    };
}
