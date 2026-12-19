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
/// <item>a portrait that comes out differently drawn twice (one seed, one face, in every run), or
/// differently when the frames of its making are taken;</item>
/// <item>a frame of a portrait's making that is the wrong size or has a cell of a fourth hue;</item>
/// <item>a walk of life with a poorer wardrobe than the floor every one is held to (headgears for either
/// sex, poses, collars, trinkets), or a social standing with no walk of life;</item>
/// <item>a species the game can make a party member of with no portrait (<see cref="PortraitPictures.KindOf"/>).</item>
/// </list>
/// <para>And notes the slowest draws.</para>
/// </summary>
public static class PortraitArtAudit
{
    // The floor every walk of life is held to, so no role is drawn from a poorer wardrobe than another.
    const int MinHeadgear = 6, MinPoses = 9, MinCollars = 3, MinTrinkets = 3;

    static bool Same(Art a, Art b) => a.G.SequenceEqual(b.G) && a.Fg.SequenceEqual(b.Fg) && a.Bg.SequenceEqual(b.Bg);

    public static string BuildReport()
    {
        var sb = new StringBuilder();
        int failures = 0;
        void Fail(string s) { sb.AppendLine("  ✗ " + s); failures++; }

        sb.AppendLine("=== PORTRAIT ART AUDIT ===");
        sb.AppendLine("wardrobes:");

        // People: every value of every argument appears, each beside the others drawn in turn, so a
        // value is seen with several faces rather than one; then every walk of life, and a plate.
        var people = new List<(string what, Func<Art> draw)>();
        int n = 0;
        void Person(HumanArgs a, Plate? plate = null)
        {
            uint seed = (uint)(7919 * ++n + 101);
            string what = $"{a.Sex} {a.Age} {a.Skin} skin, {a.Eyes} {a.EyeShape} eyes, {a.Hair} {a.HairShape} hair{(a.Role is { } r ? ", " + r : "")}{(plate != null ? ", plate" : "")}, seed {seed}";
            people.Add((what, () => Sitters.Draw(a, seed, plate)));
        }
        T Nth<T>(int i) where T : struct, Enum { var all = Enum.GetValues<T>(); return all[i % all.Length]; }
        for (int i = 0; i < 6; i++)
            Person(new HumanArgs(Nth<Sex>(i), Nth<AgeBand>(i / 2), Nth<SkinColor>(i), Nth<EyeColor>(i + 2), Nth<HairColor>(i + 1), Nth<HairShape>(i), Nth<EyeShape>(i + 1)));
        foreach (var role in Enum.GetValues<Role>())
            Person(new HumanArgs(Nth<Sex>((int)role), AgeBand.Adult, Nth<SkinColor>((int)role + 3), Nth<EyeColor>((int)role), Nth<HairColor>((int)role + 2), Nth<HairShape>((int)role + 1), Nth<EyeShape>((int)role)) { Role = role, Greying = true });
        foreach (var age in new[] { 0f, 1f })
            Person(new HumanArgs(Sex.F, AgeBand.Adult, SkinColor.Pale, EyeColor.Golden, HairColor.Black, HairShape.Wavy, EyeShape.Almond) { Age01 = age, Greying = true });
        Person(new HumanArgs(Sex.M, AgeBand.Adult, SkinColor.Dark, EyeColor.Yellow, HairColor.Grey, HairShape.Curly, EyeShape.Round), new Plate { Number = 3, Caption = "Audit" });

        var beasts = Enum.GetValues<Kind>()
            .Select(k => ($"{k}", (Func<Art>)(() => Beasts.Draw(k, 17)))).ToList();

        // The frames of a portrait's making: of a person and of a beast, taken as a screen takes them.
        var filmed = new (string what, Func<Action<Art>, Art> draw)[]
        {
            ("frames of a soldier", f => Sitters.Draw(new HumanArgs(Sex.M, AgeBand.Adult, SkinColor.Bronze, EyeColor.Black, HairColor.Black, HairShape.Straight, EyeShape.Almond) { Role = Role.Military }, 4242, null, f)),
            ("frames of a wolf", f => Beasts.Draw(Kind.Wolf, 4242, f)),
        };

        // Every walk of life is dressed from a wardrobe as rich as any other's.
        foreach (var social in Enum.GetValues<Cathedral.Game.Npc.SocialCategory>())
            if (PortraitPictures.RoleOf(social) == null) Fail($"social standing {social} has no walk of life (PortraitPictures.RoleOf)");
        foreach (var role in Enum.GetValues<Role>())
        {
            if (!Wardrobe.Outfits.TryGetValue(role, out var o)) { Fail($"{role}: no outfit (Wardrobe.Outfits)"); continue; }
            foreach (bool male in new[] { true, false })
            {
                int g = o.Garb.Count(kv => kv.Value > 0 && Wardrobe.Fits(kv.Key, male));
                if (g < MinHeadgear) Fail($"{role}: {g} headgears for a {(male ? "man" : "woman")}, not at least {MinHeadgear}");
            }
            int poses = o.Pose.Count(kv => kv.Value > 0), collars = o.Collar.Count(kv => kv.Value > 0), jewels = o.Jewel.Count(kv => kv.Value > 0);
            if (poses < MinPoses) Fail($"{role}: {poses} poses, not at least {MinPoses}");
            if (collars < MinCollars) Fail($"{role}: {collars} collars, not at least {MinCollars}");
            if (jewels < MinTrinkets) Fail($"{role}: {jewels} trinkets (none counted), not at least {MinTrinkets}");
            sb.AppendLine($"  {role,-10} headgear {o.Garb.Count(kv => Wardrobe.Fits(kv.Key, true))} for a man, {o.Garb.Count(kv => Wardrobe.Fits(kv.Key, false))} for a woman; {poses} poses, {collars} collars, {jewels} trinkets");
        }

        var all = people.Concat(beasts).ToList();
        var results = new (string what, double ms, List<string> faults)[all.Count];
        // Two at a time, as a conversation draws its two faces: enough for state shared between threads
        // to show, and each face already spreads its render over the cores. Unbounded, fifty renders
        // fought for four cores and the audit took three times as long.
        System.Threading.Tasks.Parallel.For(0, all.Count, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 2 }, i =>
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
                if (i % 3 == 0)      // a portrait takes a second or two: one in three is drawn twice
                {
                    again = draw();
                    if (!Same(again, art)) faults.Add($"{what}: drawn twice, came out different");
                }
            }
            results[i] = (what, ms, faults);
        });
        foreach (var r in results) foreach (var f in r.faults) Fail(f);

        int framesTaken = 0;
        foreach (var (what, draw) in filmed)
        {
            var frames = new List<Art>();
            Art art;
            try { art = draw(frames.Add); }
            catch (Exception e) { Fail($"{what}: threw {e.GetType().Name}: {e.Message}"); continue; }
            framesTaken += frames.Count;
            if (frames.Count < 3) Fail($"{what}: {frames.Count} frames, not at least 3");
            foreach (var f in frames)
            {
                if (f.W != PortraitPictures.Width || f.H != PortraitPictures.Height) { Fail($"{what}: a frame of {f.W}x{f.H}"); break; }
                if (Enumerable.Range(0, f.G.Length).FirstOrDefault(k => (AreaArtAudit.StrayHue(f.Fg[k]) ?? AreaArtAudit.StrayHue(f.Bg[k])) != null, -1) is int k && k >= 0)
                { Fail($"{what}: frame '{f.Caption}' cell {k % f.W},{k / f.W} is {AreaArtAudit.StrayHue(f.Fg[k]) ?? AreaArtAudit.StrayHue(f.Bg[k])}"); break; }
            }
            if (!Same(art, draw(_ => { }))) Fail($"{what}: the portrait comes out differently when its frames are taken");
        }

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

        sb.AppendLine($"people drawn: {people.Count}, beasts and reptiles drawn: {beasts.Count}, frames of their making checked: {framesTaken}");
        sb.AppendLine("slowest:");
        foreach (var r in results.OrderByDescending(r => r.ms).Take(5))
            sb.AppendLine($"  {r.what,-80} {r.ms,7:0.0} ms");

        if (failures > 0) sb.AppendLine($"--- {failures} FAILURE(S) ---");
        else sb.AppendLine("OK");
        return sb.ToString();
    }
}
