using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Cathedral.Game.Scene;

namespace Cathedral.Game.AreaArt;

/// <summary>
/// <c>--area-art-tour &lt;out.json&gt; [filter] [ids] [hours] [all]</c>: the pictures of real places.
///
/// <para>The gallery (<c>tools/area_art</c>) draws every generator out of any location, with no
/// surroundings. This builds the locations themselves — every wild and settled factory, at a few
/// location ids — and draws each area's picture as the game would on a visit, against the
/// <see cref="Surround"/> the build gave it: the castle on the skyline of its wall foot, the five
/// areas of a ruin dealt five compositions. Outdoor areas only, unless <c>all</c> is given.</para>
///
/// <para>Writes the gallery's JSON lines (<c>tools/area_art/sheet.py</c> sheets them; the label is
/// <c>LOCATION · Area · Generator</c>) and, beside it, <c>&lt;out&gt;.spec.jsonl</c>: one line per
/// picture with its generator, seed and hour, from which another build of the generators can draw the
/// same places to compare (a "before").</para>
/// </summary>
public static class AreaArtTour
{
    public static string Run(string outPath, string filter = ".", string ids = "11", string hours = "day", bool all = false)
    {
        var re = new Regex(filter, RegexOptions.IgnoreCase);
        var idList = ids.Split(',').Select(int.Parse).ToArray();
        var tods = hours.Split(',').Select(h => Enum.Parse<Tod>(h, true)).ToArray();
        var places = Places().Where(p => re.IsMatch(p.Label)).ToList();

        var json = new StringBuilder("[");
        var spec = new StringBuilder();
        bool first = true;
        int drawn = 0;
        var stdout = Console.Out;
        foreach (var (label, create) in places)
        foreach (int id in idList)
        {
            Scene.Scene scene;
            Console.SetOut(TextWriter.Null);   // the factories are chatty
            try { scene = create().Build(id); }
            catch (Exception ex) { Console.SetOut(stdout); Console.WriteLine($"{label} {id}: build failed: {ex.Message}"); continue; }
            finally { Console.SetOut(stdout); }

            var outdoor = scene.Sections.Where(s => all || !s.IsInterior).SelectMany(s => s.Areas).ToList();
            foreach (var area in outdoor)
            {
                if (!AreaPictures.Generators.TryGetValue(area.GetType(), out var gen)) continue;
                var own = scene.AreaSurrounds.TryGetValue(area.Id, out var s) ? s : scene.Surround;
                string place = area.StableKey.Length > 0 ? area.StableKey : area.DisplayName;
                uint seed = unchecked((uint)GameRng.DerivedSeed($"area-art|{id}|{place}"));
                // Without a world a ruin was nothing in particular: draw it also as the ruin of a few
                // of the things history leaves, as it would stand in one.
                var variants = own.Landmark == Landmark.Ruin && own.Was == Landmark.None
                    ? new[] { own, own with { Was = Landmark.Castle }, own with { Was = Landmark.Temple }, own with { Was = Landmark.Palace } }
                    : new[] { own };
                foreach (var around in variants)
                foreach (var tod in tods)
                {
                    string name = $"{label}{(around.Was != Landmark.None && around.Landmark == Landmark.Ruin ? $" ({around.Was.ToString().ToUpper()})" : "")} {id} · {area.DisplayName} · {gen.Name}";
                    var art = gen.Generate(seed, AreaPictures.Width, AreaPictures.Height, tod, around, scene.Cover);
                    if (!first) json.Append(',');
                    first = false;
                    Append(json, "tour", name, seed, tod, art);
                    spec.Append(JsonSerializer.Serialize(new
                    {
                        area = name, generator = gen.Name, seed, hour = tod.ToString().ToLower(),
                        terrain = around.Terrain.ToString(), landmark = around.Landmark.ToString(), was = around.Was.ToString(),
                        near = around.Near, features = around.Features.ToString(), sibling = around.Sibling, siblings = around.Siblings,
                    })).Append('\n');
                    drawn++;
                }
            }
        }
        json.Append(']');
        File.WriteAllText(outPath, json.ToString());
        File.WriteAllText(Path.ChangeExtension(outPath, ".spec.jsonl"), spec.ToString());
        return $"{places.Count} location kind(s) x {idList.Length} id(s): {drawn} picture(s); wrote {outPath}";
    }

    /// <summary>Every location factory the game registers, wild and settled, by a label.</summary>
    private static IEnumerable<(string Label, Func<SceneFactory> Create)> Places()
    {
        yield return ("PLAIN", () => new Scene.Plain.PlainSceneFactory());
        yield return ("FOREST", () => new Scene.Forest.ForestSceneFactory());
        yield return ("MOUNTAIN", () => new Scene.Mountain.MountainSceneFactory());
        yield return ("PEAK", () => new Scene.Peak.PeakSceneFactory());
        yield return ("COAST", () => new Scene.Coast.CoastSceneFactory());
        foreach (var c in Scene.Shared.ClimateSceneFactories.All) yield return (c.AuditLabel, c.Create);
        foreach (var s in Scene.Settled.SettledSceneFactories.All) yield return (s.AuditLabel, s.Create);
    }

    /// <summary>One picture in the gallery's JSON line format.</summary>
    internal static void Append(StringBuilder json, string set, string area, uint seed, Tod tod, Art art)
    {
        var pal = new Dictionary<uint, int>();
        var palList = new List<string>();
        int Idx(uint col)
        {
            if (!pal.TryGetValue(col, out int i)) { i = palList.Count; pal[col] = i; palList.Add(col.ToString("x6")); }
            return i;
        }
        var fg = new int[art.G.Length]; var bg = new int[art.G.Length];
        for (int i = 0; i < art.G.Length; i++) { fg[i] = Idx(art.Fg[i]); bg[i] = Idx(art.Bg[i]); }
        json.Append($"{{\"set\":\"{set}\",\"size\":\"{art.W}×{art.H}\",\"area\":{JsonSerializer.Serialize(area)},\"seed\":{seed},\"hour\":\"{tod.ToString().ToLower()}\",\"caption\":{JsonSerializer.Serialize(art.Caption)},\"ms\":0,\"w\":{art.W},\"h\":{art.H},");
        json.Append("\"g\":").Append(JsonSerializer.Serialize(new string(art.G))).Append(',');
        json.Append("\"pal\":[").Append(string.Join(',', palList.Select(s => $"\"{s}\""))).Append("],");
        json.Append("\"fg\":[").Append(string.Join(',', fg)).Append("],");
        json.Append("\"bg\":[").Append(string.Join(',', bg)).Append("]}");
        json.Append('\n');
    }
}
