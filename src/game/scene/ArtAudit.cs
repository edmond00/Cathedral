using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using Cathedral.Glyph;
using Cathedral.Glyph.Microworld;
using Cathedral.Game.History;
using Cathedral.Game.History.Lore;
using Cathedral.Game.Narrative;
using Cathedral.Game.Narrative.ModiMentis;
using Cathedral.Game.Npc;
using Cathedral.Game.Npc.Generation;
using Cathedral.Game.Scene.Settled;

namespace Cathedral.Game.Scene;

/// <summary>
/// <c>--art-audit [out.json]</c>: builds sample worlds whole (terrain, history, the settled map),
/// publishes each as the game does, builds every settled place that has art, and checks the art.
///
/// <para>Every way of getting it wrong is silent: a piece showing what nobody in its region could
/// know, a battle in marble, one subject twice in a room, a place whose art changes between two
/// visits, a mind of history that breaks a rule of minds or whose id names nothing when the save comes back,
/// somebody who holds an opinion no book of their region tells, a lore subject a book
/// tells and nobody wrote an image of. It also gathers what the art comes to — how many pieces, of
/// what, how they are taken — and, with a path, writes it as JSON with examples.</para>
/// </summary>
public static class ArtAudit
{
    /// <summary>Moons sampled: a generic held world, a visited one, an unvisited one, and two lore worlds.</summary>
    private static readonly int[] Sample = { 0, 2, 7, 23, 117 };

    /// <summary>At most this many settled places of each world are built, every k-th in vertex order.</summary>
    private const int PlacesPerWorld = 90;

    /// <summary>Of those, this many are built a second time, to see their art come out the same.</summary>
    private const int RebuiltPerWorld = 20;

    private const double MinArtShare = 0.30;

    public static string BuildReport(string? jsonPath = null)
    {
        var sb = new StringBuilder();
        var faults = new List<string>();
        sb.AppendLine("ART AUDIT");
        sb.AppendLine("=========");
        sb.AppendLine();

        CheckLore(sb, faults);
        CheckHistoricalMinds(faults);

        // The picture kit cannot see the game's types, so it names the kinds and stances again; by name and order.
        if (!Enum.GetNames<SubjectKind>().SequenceEqual(Enum.GetNames<MindArt.IconSubject>()))
            faults.Add("MindArt.IconSubject does not list SubjectKind's names in its order");
        if (!Enum.GetNames<Stance>().Skip(1).SequenceEqual(Enum.GetNames<MindArt.OpinionStance>()))
            faults.Add("MindArt.OpinionStance does not list Stance's names in its order, but for the neutral one");

        var (positions, triangles) = IcosphereGeometry.Build(Config.GlyphSphere.SphereSubdivisions, Config.GlyphSphere.SphereRadius);
        var adjacency = IcosphereGeometry.Adjacency(positions.Count, triangles);

        var json = new List<object>();
        var people = new Dictionary<SocialCategory, (int People, int Opinions)>();
        var minds = new MindTally();
        var byMedium = new Dictionary<ArtMedium, int>();
        var byKind = new Dictionary<SubjectKind, int>();
        var sitesLeft = new SiteTally();
        var byStance = new Dictionary<Stance, int>();
        sb.AppendLine("WORLDS");
        sb.AppendLine("------");
        sb.AppendLine("  moon  world            status     places  w/ art  pieces  distorted  lore  subjects(shown/known)  regions(art/all)  ms");
        foreach (int ordinal in Sample)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            int seed = SkyMoons.WorldSeed(ordinal);
            var world = HeadlessWorld.Build(seed, positions, adjacency);
            var (history, map) = WorldVariantAudit.PeopleWorld(world);
            WorldSites.Publish(map, history, v => world.Biome[v], v => world.Regions.RegionAt(v));
            string where = $"moon {ordinal} ({history.World.Name})";
            CheckStandIns(faults, where, history);

            var factories = SettledSceneFactories.All.ToDictionary(e => e.Key, e => e);
            var pieces = new List<(int Vertex, string Place, string Area, ArtPiecePointOfInterest Piece)>();
            int places = 0, withArt = 0, areas = 0, areasWithArt = 0, things = 0;
            var byPlaceKind = new Dictionary<string, (int Places, int Pieces)>();
            var regionsWithArt = new HashSet<int>();
            var sites = map.Sites.OrderBy(s => s.Key)
                .Where(s => factories.TryGetValue(s.Value.Key, out var e) && PlacesArt(e.Create())).ToList();
            int step = Math.Max(1, sites.Count / PlacesPerWorld);
            foreach (var (vertex, site) in sites.Where((s, i) => i % step == 0))
            {
                var entry = factories[site.Key];
                var factory = entry.Create();
                places++;
                Scene scene;
                try { scene = factory.Build(vertex); }
                catch (Exception ex) { faults.Add($"{where}: the {site.Key} at vertex {vertex} threw {ex.GetType().Name}: {ex.Message}"); continue; }
                var here = scene.AllAreas.SelectMany(a => a.PointsOfInterest.OfType<ArtPiecePointOfInterest>().Select(p => (a, p))).ToList();
                areas += scene.AllAreas.Count();
                areasWithArt += scene.AllAreas.Count(a => a.PointsOfInterest.Any(p => p is ArtPiecePointOfInterest));
                things += scene.AllAreas.Sum(a => a.PointsOfInterest.Count);
                var pk = byPlaceKind.GetValueOrDefault(site.Key);
                byPlaceKind[site.Key] = (pk.Places + 1, pk.Pieces + here.Count);
                if (here.Count > 0) { withArt++; regionsWithArt.Add(WorldSites.RegionAt(vertex)); }
                CheckScene(faults, where, history, vertex, here.Select(h => h.p).ToList());
                CheckSites(faults, where, history, vertex, scene, sitesLeft);
                if (here.Count > 0 && withArt <= RebuiltPerWorld)
                {
                    // The same place built again, by a factory of its own as each visit is, has the same art.
                    static string Art(Scene s) => string.Join("|", s.AllAreas.SelectMany(a => a.PointsOfInterest.OfType<ArtPiecePointOfInterest>()
                        .Select(p => $"{a.DisplayName}:{p.DisplayName}:{p.Descriptions[0]}")));
                    if (Art(entry.Create().Build(vertex)) != Art(scene))
                        faults.Add($"{where}: the {site.Key} at vertex {vertex} has other art when built again");
                }
                foreach (var (a, p) in here) pieces.Add((vertex, site.Origin.Name, a.DisplayName, p));
            }

            int distorted = pieces.Count(p => p.Piece.Subject.Distortion != null);
            int lore = pieces.Count(p => p.Piece.Subject.Subject is HistoricEvent { Scope: HistoryScope.Empire } or HistoricInfo { Scope: HistoryScope.Empire });
            int knownTotal = Enumerable.Range(0, history.Geography.Regions.Count).Sum(r => ArtKnowledge.InRegion(history, r).Count);
            int shown = pieces.Select(p => p.Piece.Subject.Key).Distinct().Count();
            int knowingRegions = Enumerable.Range(0, history.Geography.Regions.Count).Count(r => ArtKnowledge.InRegion(history, r).Count > 0);
            sb.AppendLine($"  {ordinal,4}  {Trim(history.World.Name, 15),-15}  {history.World.Status,-9}  {places,6}  {withArt,6}  {pieces.Count,6}  {distorted,9}  {lore,4}  "
                        + $"{shown,8}/{knownTotal,-12}  {regionsWithArt.Count,5}/{history.Geography.Regions.Count,-10} {sw.ElapsedMilliseconds,4}");
            sb.AppendLine($"        areas {areas}, with art {areasWithArt} ({Pct(areasWithArt, areas)}); objects {things}, of which art {pieces.Count} ({Pct(pieces.Count, things)}); "
                        + "pieces per place: " + string.Join(", ", byPlaceKind.OrderByDescending(k => k.Value.Places).Take(8)
                              .Select(k => $"{k.Key} {(double)k.Value.Pieces / k.Value.Places:0.0}")));
            if (places > 20 && withArt < places * MinArtShare && knowingRegions > history.Geography.Regions.Count / 2)
                faults.Add($"{where}: only {withArt} of {places} settled places have art, though most regions know something");

            foreach (var p in pieces)
            {
                byMedium[p.Piece.Medium] = byMedium.GetValueOrDefault(p.Piece.Medium) + 1;
                byKind[p.Piece.Subject.Kind] = byKind.GetValueOrDefault(p.Piece.Subject.Kind) + 1;
                byStance[p.Piece.Depiction.Stance] = byStance.GetValueOrDefault(p.Piece.Depiction.Stance) + 1;
            }
            CheckMinds(faults, where, history, minds);
            CheckPeople(faults, where, history, people);
            json.Add(WorldJson(ordinal, history, places, withArt, pieces, regionsWithArt.Count, knownTotal, shown));
        }
        WorldSites.Clear();
        sb.AppendLine();

        sb.AppendLine("PIECES BY MEDIUM");
        foreach (var m in ArtMedia.All) sb.AppendLine($"  {m,-16} {byMedium.GetValueOrDefault(m),5}");
        sb.AppendLine($"  places with an altar {sitesLeft.WithAltar}; art sites left as a worn stone {sitesLeft.Stones}, for want of anything known");
        sb.AppendLine("PIECES BY SUBJECT KIND");
        foreach (var k in Enum.GetValues<SubjectKind>()) sb.AppendLine($"  {k,-16} {byKind.GetValueOrDefault(k),5}");
        sb.AppendLine("PIECES BY STANCE");
        foreach (var s in Enum.GetValues<Stance>()) sb.AppendLine($"  {s,-16} {byStance.GetValueOrDefault(s),5}");
        sb.AppendLine();
        sb.AppendLine("MINDS OF HISTORY");
        sb.AppendLine($"  {minds.Opinions} opinions and {minds.Images} iconographies of the sampled worlds held to the rules of a mind, "
                    + $"{minds.Kinds.Count} of {HistoricalMindCount} kinds of opinion met");
        sb.AppendLine($"  a region's opinion has {(minds.Opinions == 0 ? 0 : (double)minds.Related / minds.Opinions):0.0} related ones beside it; "
                    + $"{Pct(minds.WithRelated, minds.Opinions)} have at least one");
        foreach (var ((kind, stance), name) in minds.Kinds) sb.AppendLine($"    {kind,-16} {stance,-7} {name}");
        sb.AppendLine("OPINIONS A PERSON HOLDS, by walk of life");
        foreach (var c in Enum.GetValues<SocialCategory>())
        {
            var (n, held) = people.GetValueOrDefault(c);
            var (least, most) = NpcHistory.Count(c);
            sb.AppendLine($"  {c,-16} {(n == 0 ? 0 : (double)held / n):0.0}   (wants {least} to {most})");
        }
        foreach (var m in ArtMedia.All.Where(m => byMedium.GetValueOrDefault(m) == 0))
            faults.Add($"no sampled world has a piece of {m}");
        sb.AppendLine();

        if (jsonPath != null)
        {
            System.IO.File.WriteAllText(jsonPath, JsonSerializer.Serialize(new { worlds = json, media = byMedium.ToDictionary(k => k.Key.ToString(), k => k.Value),
                kinds = byKind.ToDictionary(k => k.Key.ToString(), k => k.Value), stances = byStance.ToDictionary(k => k.Key.ToString(), k => k.Value) },
                new JsonSerializerOptions { WriteIndented = true }));
            sb.AppendLine($"wrote {jsonPath}");
        }

        sb.AppendLine("VERDICT");
        sb.AppendLine("-------");
        if (faults.Count == 0) sb.AppendLine("  No faults.");
        else
        {
            sb.AppendLine($"  {faults.Count} fault(s):");
            foreach (var f in faults.Take(60)) sb.AppendLine($"    ✗ {f}");
        }
        return sb.ToString();
    }

    private static bool PlacesArt(SceneFactory f)
        => (bool)(typeof(SceneFactory).GetProperty("PlacesArt", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(f) ?? false);

    /// <summary>The lore's images: every subject the empire's books tell has some written by hand, of known stances.</summary>
    private static void CheckLore(StringBuilder sb, List<string> faults)
    {
        var lore = EmpireLore.Instance;
        var events = lore.Books.SelectMany(b => b.CitedEvents).Distinct().ToList();
        var entities = events.SelectMany(e => e.Involved).Where(Iconography.IsSubject).Distinct().ToList();
        int own = 0;
        foreach (var s in events.Cast<object>().Concat(entities))
        {
            if (lore.HasOwnIconography(s)) own++;
            else faults.Add($"the lore subject {Iconography.TitleOf(s)} is told by an empire book and has no image written by hand (lore/14_iconography.md)");
        }
        foreach (var e in events.Where(e => e is ChronicleEvent && e.DepictedAs == null))
            faults.Add($"the lore event {Iconography.TitleOf(e)} is a chronicle entry with no kind (lore/14_iconography.md)");
        sb.AppendLine("LORE");
        sb.AppendLine("----");
        sb.AppendLine($"  {events.Count} events and {entities.Count} people, houses, faiths and places told by the empire's books; {own} with images written by hand, "
                    + $"{events.Concat<object>(entities).Sum(s => Iconography.Of(s, null).Count)} images.");
        sb.AppendLine();
    }

    private static int HistoricalMindCount => Enum.GetValues<EventKind>().Length * Opinions.Stances.Count;

    /// <summary>The table of the historical minds: one for each kind of event and stance, no two of one name.</summary>
    private static void CheckHistoricalMinds(List<string> faults)
    {
        var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var kind in Enum.GetValues<EventKind>())
            foreach (var stance in Opinions.Stances)
            {
                if (!HistoricalMinds.Has(kind, stance)) { faults.Add($"no historical mind for a {kind} taken in {stance}"); continue; }
                var mind = HistoricalMinds.Of(kind, stance);
                if (!mind.Name.Contains("{0}")) faults.Add($"the name '{mind.Name}' ({kind}, {stance}) does not say of what");
                if (!names.TryAdd(mind.Name, $"{kind} {stance}")) faults.Add($"'{mind.Name}' names both {names[mind.Name]} and {kind} {stance}");
            }
    }

    private sealed class MindTally
    {
        public int Opinions, Images, Related, WithRelated;
        /// <summary>The kinds of opinion met, each with the name the first of it bore.</summary>
        public readonly SortedDictionary<(EventKind, Stance), string> Kinds = new();
        public readonly HashSet<string> Seen = new();
    }

    /// <summary>
    /// The minds of history of one world, every one of them held to what a registered mind is held to at
    /// startup (<see cref="ModusMentisRuleValidator.ViolationsOf"/>) and to the persona lint, and rebuilt
    /// from its id alone. They are in no registry, so nothing else would.
    /// </summary>
    private static void CheckMinds(List<string> faults, string where, WorldHistory world, MindTally tally)
    {
        var skills = Cathedral.Fight.FightingSkillRegistry.Instance.GetAll().ToList();
        int regions = world.Geography.Regions.Count;
        var checkedIds = new HashSet<string>();
        // A title that is a sentence reads as one after "of": "Providence of the cold lasts twice its time".
        foreach (var c in world.Chronology.Events.OfType<ChronicleEvent>().Where(c => c.Title.Length == 0 && c.ArtTitle == null))
            if (tally.Seen.Add(Iconography.TitleOf(c)[..8])) faults.Add($"{where}: an event has no title for art or a mind to bear: {c.Text}");
        for (int region = 0; region < regions; region++)
        {
            var told = Opinions.InRegion(world, region);
            foreach (var o in told)
            {
                if (region % 4 == 0)
                {
                    int related = told.Count(x => x.Event != o.Event && HistoryGraph.AreRelated(o.Event, x.Event));
                    tally.Related += related;
                    if (related > 0) tally.WithRelated++;
                    tally.Opinions++;
                }
                tally.Kinds.TryAdd((o.Kind, o.Stance), HistoricalModusMentis.Of(o).DisplayName);
                foreach (HistoryModusMentis mind in new HistoryModusMentis[] { HistoricalModusMentis.Of(o), new IconographyModusMentis(IconographyModusMentis.Prefix + o.Key) })
                {
                    if (!checkedIds.Add(mind.ModusMentisId)) continue;
                    if (mind is IconographyModusMentis) tally.Images++;
                    foreach (var v in ModusMentisRuleValidator.ViolationsOf(mind, skills)) faults.Add($"{where}: {v}");
                    // One fault a kind is enough to say it: every event of the kind has the same wording.
                    foreach (var l in PersonaLint.Check(mind))
                        if (tally.Seen.Add($"{(mind as HistoricalModusMentis)?.Stance}{o.Kind}{l}")) faults.Add($"{where}: {mind.DisplayName}: {l}");
                    var again = HistoryModusMentis.Known(mind.ModusMentisId);
                    if (again == null) faults.Add($"{where}: '{mind.ModusMentisId}' names nothing when rebuilt from its id");
                    else if (again.DisplayName != mind.DisplayName || again.PersonaPrompt != mind.PersonaPrompt || again.StyleInstruction != mind.StyleInstruction)
                        faults.Add($"{where}: '{mind.ModusMentisId}' rebuilt from its id is another mind");
                    foreach (var text in new[] { mind.DisplayName, mind.MenuDescription, mind.PersonaPrompt, mind.StyleInstruction, mind.PersonaTone, mind.PersonaReminder, mind.SkillMeans })
                        if (text.Contains('{') || text.Contains('}') || text.Contains("something long ago"))
                            faults.Add($"{where}: {mind.ModusMentisId} has a blank left in it: {Trim(text, 90)}");
                }
            }
        }
    }

    /// <summary>What the people of a world would hold: never what no book of their region tells, never an event twice.</summary>
    private static void CheckPeople(List<string> faults, string where, WorldHistory world, Dictionary<SocialCategory, (int People, int Opinions)> tally)
    {
        for (int region = 0; region < world.Geography.Regions.Count; region++)
        {
            var told = Opinions.InRegion(world, region).ToHashSet();
            if (told.Count == 0) continue;
            foreach (var walk in Enum.GetValues<SocialCategory>())
            {
                var held = NpcHistory.Draw(world, region, walk, GameRng.For($"art_audit_{region}_{walk}"));
                var (n, sum) = tally.GetValueOrDefault(walk);
                tally[walk] = (n + 1, sum + held.Count);
                if (held.Any(o => !told.Contains(o))) faults.Add($"{where}: a {walk} of region {region} holds what no book there tells");
                if (held.Select(o => o.Key).Distinct().Count() != held.Count) faults.Add($"{where}: a {walk} of region {region} holds two opinions of one event");
                if (held.Count > NpcHistory.Count(walk).Most) faults.Add($"{where}: a {walk} of region {region} holds {held.Count} opinions");
            }
        }
    }

    /// <summary>
    /// The names of history go to the model as stand-ins and come back as they were
    /// (<see cref="Cathedral.Game.Narrative.HistoricNameFaking"/>): no coined name is left in what is sent, and
    /// what returns is the text itself.
    /// </summary>
    private static void CheckStandIns(List<string> faults, string where, WorldHistory history)
    {
        var events = history.Chronology.Events.Where(Iconography.IsSubject).ToList();
        int step = Math.Max(1, events.Count / 40);   // few enough that the pools of stand-ins are not used up
        foreach (var e in events.Where((_, i) => i % step == 0))
        {
            string told = Telling.Of(e), sent = Cathedral.Game.Narrative.HistoricNameFaking.Fake(told);
            if (Cathedral.Game.Narrative.HistoricNameFaking.Real(sent) != told)
                faults.Add($"{where}: a telling does not come back from its stand-ins: {told} / {sent}");
            foreach (var word in sent.Split(' ', ',', '.', ';', ':').Where(history.Language.Coined.ContainsKey))
                faults.Add($"{where}: the model is sent the coined name '{word}': {sent}");
        }
    }

    private sealed class SiteTally { public int WithAltar, Stones; }

    /// <summary>The art sites (<see cref="ArtSites"/>): a stone is left only where nothing known is unshown.</summary>
    private static void CheckSites(List<string> faults, string where, WorldHistory history, int vertex, Scene scene, SiteTally tally)
    {
        var pois = scene.AllAreas.SelectMany(a => a.PointsOfInterest).ToList();
        if (pois.Any(p => p is AltarPointOfInterest)) tally.WithAltar++;
        int stones = pois.Count(p => p.IsArtSite);
        tally.Stones += stones;
        if (stones == 0) return;
        var shown = pois.OfType<ArtPiecePointOfInterest>().Select(p => p.Subject.Key).ToHashSet();
        if (ArtKnowledge.InRegion(history, WorldSites.RegionAt(vertex)).Any(k => !shown.Contains(k.Key) && ArtMedia.Shows(ArtMedium.Altar, k)))
            faults.Add($"{where}: an art site at vertex {vertex} was left a stone, though its region knows a faith");
    }

    private static void CheckScene(List<string> faults, string where, WorldHistory history, int vertex, List<ArtPiecePointOfInterest> pieces)
    {
        int region = WorldSites.RegionAt(vertex);
        var known = ArtKnowledge.InRegion(history, region).Select(k => k.Key).ToHashSet();
        var keys = new HashSet<string>();
        foreach (var p in pieces)
        {
            string at = $"{where}: {p.DisplayName} at vertex {vertex}";
            if (!known.Contains(p.Subject.Key)) faults.Add($"{at} shows what no book of region {region} tells");
            if (!ArtMedia.Shows(p.Medium, p.Subject)) faults.Add($"{at}: a {p.Medium} may not show a {p.Subject.Kind}");
            if (!keys.Add(p.Subject.Key)) faults.Add($"{at}: the same subject twice in one place");
            if (!Iconography.Of(p.Subject.Subject, history).Contains(p.Depiction)) faults.Add($"{at} shows an image its subject does not have");

            var icon = p.Iconography;
            if (icon == null) { faults.Add($"{at} teaches no iconography"); continue; }
            var rebuilt = new IconographyModusMentis(icon.ModusMentisId);
            if (!rebuilt.Resolves(history)) faults.Add($"{at}: its iconography '{icon.ModusMentisId}' names nothing when rebuilt from its id");
            else if (rebuilt.DisplayName != icon.DisplayName || rebuilt.MenuDescription != icon.MenuDescription)
                faults.Add($"{at}: its iconography rebuilt from its id is another mind");
            if (ModusMentisRegistry.Instance.GetModusMentis(p.MediumLore.ModusMentisId) == null)
                faults.Add($"{at}: its medium's lore '{p.MediumLore.ModusMentisId}' is not registered");
        }
    }

    private static object WorldJson(int ordinal, WorldHistory h, int places, int withArt,
                                     List<(int Vertex, string Place, string Area, ArtPiecePointOfInterest Piece)> pieces,
                                     int regionsWithArt, int knownTotal, int shown)
        => new
        {
            moon = ordinal, name = h.World.Name, status = h.World.Status.ToString(), relation = h.EmpireRelation(),
            regions = h.Geography.Regions.Count, regionsWithArt, places, placesWithArt = withArt, pieces = pieces.Count,
            distorted = pieces.Count(p => p.Piece.Subject.Distortion != null), knownSubjects = knownTotal, shownSubjects = shown,
            perPlace = pieces.GroupBy(p => p.Vertex).Select(g => g.Count()).GroupBy(n => n).OrderBy(g => g.Key).ToDictionary(g => g.Key.ToString(), g => g.Count()),
            examples = pieces.Where((p, i) => i % Math.Max(1, pieces.Count / 14) == 0).Take(14).Select(p => new
            {
                place = p.Place, area = p.Area, piece = p.Piece.DisplayName, medium = p.Piece.Medium.ToString(),
                kind = p.Piece.Subject.Kind.ToString(), stance = p.Piece.Depiction.Stance.ToString(),
                lore = p.Piece.Subject.Subject is HistoricEvent { Scope: HistoryScope.Empire } or HistoricInfo { Scope: HistoryScope.Empire },
                descriptions = p.Piece.Descriptions, book = p.Piece.Subject.Book.Name,
                mind = p.Piece.Iconography?.DisplayName, mindId = p.Piece.Iconography?.ModusMentisId,
                mindText = p.Piece.Iconography?.MenuDescription, medium_mind = p.Piece.MediumLore.DisplayName,
            }).ToList(),
        };

    private static string Pct(int part, int whole)
        => whole == 0 ? "0%" : (100.0 * part / whole).ToString("0.0", CultureInfo.InvariantCulture) + "%";

    private static string Trim(string s, int n) => s.Length <= n ? s : s[..(n - 1)] + ".";
}
