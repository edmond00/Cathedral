using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using Cathedral.Game.Narrative;
using Cathedral.Game.PortraitArt;

namespace Cathedral.Game.AreaArt;

/// <summary>
/// <c>--portrait-art-audit</c>: every portrait can be drawn.
///
/// <para>A portrait that throws is drawn as nothing and logs <c>[portrait-art]</c>, and a person whose
/// picture changes between two draws is a different face every time the dialogue opens: nothing else
/// would notice either. So this fails (✗):</para>
/// <list type="bullet">
/// <item>a person's portrait, for every value of every argument (sex, age, skin, eyes, hair, its
/// shape, the eyes' shape), that throws, is the wrong size, is almost blank, or has a cell of a fourth
/// hue;</item>
/// <item>the same for every beast and reptile a party member can be;</item>
/// <item>a portrait that comes out differently drawn twice (one seed, one face, in every run);</item>
/// <item>a species the game can make a party member of with no portrait (<see cref="PortraitPictures.KindOf"/>).</item>
/// </list>
/// <para>And notes the slowest draws.</para>
/// </summary>
public static class PortraitArtAudit
{
    public static string BuildReport()
    {
        var sb = new StringBuilder();
        int failures = 0;
        void Fail(string s) { sb.AppendLine("  ✗ " + s); failures++; }

        sb.AppendLine("=== PORTRAIT ART AUDIT ===");

        // People: every value of every argument appears, each beside the others drawn in turn, so a
        // value is seen with several faces rather than one.
        var people = new List<(string what, Func<Art> draw)>();
        int n = 0;
        void Person(HumanArgs a)
        {
            uint seed = (uint)(7919 * ++n + 101);
            string what = $"{a.Sex} {a.Age} {a.Skin} skin, {a.Eyes} {a.EyeShape} eyes, {a.Hair} {a.HairShape} hair, seed {seed}";
            people.Add((what, () => Sitters.Draw(a, seed, PortraitPictures.Width, PortraitPictures.Height, out _)));
        }
        T Nth<T>(int i) where T : struct, Enum { var all = Enum.GetValues<T>(); return all[i % all.Length]; }
        for (int i = 0; i < 15; i++)
            Person(new HumanArgs(Nth<Sex>(i), Nth<AgeBand>(i / 2), Nth<SkinColor>(i), Nth<EyeColor>(i + 2), Nth<HairColor>(i + 1), Nth<HairShape>(i), Nth<EyeShape>(i + 1)));
        foreach (var age in new[] { 0f, 0.5f, 1f })
            Person(new HumanArgs(Sex.F, AgeBand.Adult, SkinColor.Pale, EyeColor.Golden, HairColor.Black, HairShape.Wavy, EyeShape.Almond) { Age01 = age, Greying = true });

        var beasts = Enum.GetValues<Kind>()
            .Select(k => ($"{k}", (Func<Art>)(() => Beasts.Draw(k, 17, PortraitPictures.Width, PortraitPictures.Height, out _)))).ToList();

        var all = people.Concat(beasts).ToList();
        var results = new (string what, double ms, List<string> faults)[all.Count];
        System.Threading.Tasks.Parallel.For(0, all.Count, i =>
        {
            var (what, draw) = all[i];
            var faults = new List<string>();
            var sw = Stopwatch.StartNew();
            Art art, again;
            try { art = draw(); }
            catch (Exception e) { results[i] = (what, 0, new() { $"{what}: threw {e.GetType().Name}: {e.Message}" }); return; }
            double ms = sw.Elapsed.TotalMilliseconds;
            if (art.W != PortraitPictures.Width || art.H != PortraitPictures.Height || art.G.Length != art.W * art.H)
                faults.Add($"{what}: drew {art.W}x{art.H}, not {PortraitPictures.Width}x{PortraitPictures.Height}");
            else
            {
                int ink = art.G.Count(ch => ch != ' ' && ch != '\0');
                if (ink < art.G.Length / 10) faults.Add($"{what}: almost blank ({ink} of {art.G.Length} cells drawn)");
                for (int k = 0; k < art.G.Length; k++)
                {
                    string? stray = AreaArtAudit.StrayHue(art.Fg[k]) ?? AreaArtAudit.StrayHue(art.Bg[k]);
                    if (stray == null) continue;
                    faults.Add($"{what}: cell {k % art.W},{k / art.W} '{art.G[k]}' is {stray}");
                    break;
                }
                again = draw();
                if (!again.G.SequenceEqual(art.G) || !again.Fg.SequenceEqual(art.Fg) || !again.Bg.SequenceEqual(art.Bg))
                    faults.Add($"{what}: drawn twice, came out different");
            }
            results[i] = (what, ms, faults);
        });
        foreach (var r in results) foreach (var f in r.faults) Fail(f);

        // Every species a party member can be has a portrait.
        foreach (var (name, kind) in PortraitPictures.SpeciesKinds())
            if (kind == null) Fail($"species {name} has no portrait (add it to PortraitPictures.KindOf)");

        // The human species of fifty worlds: four to twelve each, pools by the three rules, names and
        // looks their own, and the same drawn twice (the species screen asks before the world is built,
        // the save after; both must get the very same peoples).
        int worlds = 50, total = 0, shortPeoples = 0;
        var shortRegions = new int[Peoples.Regions.Length];
        for (int moon = 0; moon < worlds; moon++)
        {
            int seed = Cathedral.Glyph.SkyMoons.WorldSeed(moon);
            var list = Peoples.Of(seed);
            total += list.Count;
            if (list.Count < Peoples.MinCount || list.Count > Peoples.MaxCount)
                Fail($"world of moon {moon}: {list.Count} human species, not {Peoples.MinCount} to {Peoples.MaxCount}");
            foreach (var p in list)
            {
                if (Peoples.Fault(p.Pools) is string fault) Fail($"world of moon {moon}: {p.Name}: {fault}");
                bool isShort = false;
                for (int r = 0; r < Peoples.Regions.Length; r++)
                    if (p.Pools[r] < Peoples.PartsIn(r)) { shortRegions[r]++; isShort = true; }
                if (isShort) shortPeoples++;
            }
            if (list.Select(p => p.Name).Distinct().Count() != list.Count) Fail($"world of moon {moon}: two species share a name");
            if (list.Select(p => (p.Skin, p.Eyes, p.Hair, p.HairShape, p.EyeShape)).Distinct().Count() != list.Count)
                Fail($"world of moon {moon}: two species look alike in all five");
            if (list.Any(p => p.Name.Any(c => c > 127))) Fail($"world of moon {moon}: a species name is not ASCII");
        }
        sb.AppendLine($"human species: {total} over {worlds} worlds, pools of {Peoples.TotalPoints} points "
                    + $"(at most {string.Join("/", Enumerable.Range(0, Peoples.Regions.Length).Select(Peoples.MaxPool))})");
        // A pool may be too short to give each organ of its region a first point: say how often.
        sb.AppendLine($"short of a first point for every organ: {shortPeoples} of {total} species ("
                    + string.Join(", ", Enumerable.Range(0, Peoples.Regions.Length)
                        .Select(r => $"{Peoples.RegionName(r)} {shortRegions[r]}")) + ")");
        var first = Peoples.Of(Cathedral.Glyph.SkyMoons.WorldSeed(0));
        foreach (var p in first)
            sb.AppendLine($"  {p.Name,-12} {p.Skin,-6} skin, {p.Eyes,-6} {p.EyeShape,-7} eyes, {p.Hair,-6} {p.HairShape,-8} hair, pools {string.Join(" ", p.Pools)}");

        sb.AppendLine($"people drawn: {people.Count}, beasts and reptiles drawn: {beasts.Count}");
        sb.AppendLine("slowest:");
        foreach (var r in results.OrderByDescending(r => r.ms).Take(5))
            sb.AppendLine($"  {r.what,-80} {r.ms,7:0.0} ms");

        if (failures > 0) sb.AppendLine($"--- {failures} FAILURE(S) ---");
        else sb.AppendLine("OK");
        return sb.ToString();
    }
}
