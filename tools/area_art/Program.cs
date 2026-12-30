using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using Cathedral.Game.AreaArt;

// dotnet run -c Release -- <out.html> [sizes=160x80] [filter=.] [seeds=1,2,3] [hours=all|dawn,day,dusk,night] [before.json]
// ART_C=<0..1> in the environment overrides Converter.Contrast, to compare contrast levels.
// ART_D=<0..1> overrides Converter.Darkness, to compare how dark the pictures are drawn.
// ART_COVER=open|wooded|jungle draws every picture as standing in that country (Cover).
// ART_CTX=landmark=Castle,near=0.8,terrain=Mountain,was=Temple,features=Rubble|Statue,sibling=1,siblings=4
// draws every picture against those surroundings (Surround), as the game draws an area of such a place.
//
// Draws every area generator (or those whose name matches the filter) at each seed, size and hour,
// times each one, and writes a self-contained gallery page plus the raw data beside it (<out>.json),
// which a later run can show as its "before". The generators are the game's own (src/game/art/area).

string outPath = args.Length > 0 ? args[0] : "gallery.html";
// 160x80 is the game's size: the room of 80x40 terminal cells, drawn in half cells.
var sizes = (args.Length > 1 ? args[1] : "160x80").Split(',')
    .Select(t => t.Split('x')).Select(a => (W: int.Parse(a[0]), H: int.Parse(a[1]))).ToArray();
var filter = new Regex(args.Length > 2 ? args[2] : ".", RegexOptions.IgnoreCase);
uint[] seeds = (args.Length > 3 ? args[3] : "1,2,3").Split(',').Select(uint.Parse).ToArray();
string hoursArg = args.Length > 4 ? args[4] : "all";
var hours = hoursArg == "all"
    ? new[] { Tod.Dawn, Tod.Day, Tod.Dusk, Tod.Night }
    : hoursArg.Split(',').Select(h => Enum.Parse<Tod>(h, true)).ToArray();
string beforePath = args.Length > 5 ? args[5] : null;

if (float.TryParse(Environment.GetEnvironmentVariable("ART_C"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var artC)) Converter.Contrast = artC; // ART_C=0..1 draws at another contrast, for comparisons
if (float.TryParse(Environment.GetEnvironmentVariable("ART_D"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var artD)) Converter.Darkness = artD; // ART_D=0..1 draws darker, for comparisons
var cover = Enum.TryParse<Cover>(Environment.GetEnvironmentVariable("ART_COVER") ?? "", true, out var cv) ? cv : Cover.Open;
Surround around = null;
if (Environment.GetEnvironmentVariable("ART_CTX") is { Length: > 0 } ctx)
{
    var kv = ctx.Split(',').Select(p => p.Split('=')).ToDictionary(p => p[0].Trim().ToLower(), p => p.Length > 1 ? p[1].Trim() : "");
    string V(string k) => kv.TryGetValue(k, out var v) ? v : null;
    around = new Surround
    {
        Landmark = V("landmark") is { } lm ? Enum.Parse<Landmark>(lm, true) : Landmark.None,
        Was = V("was") is { } w ? Enum.Parse<Landmark>(w, true) : Landmark.None,
        Terrain = V("terrain") is { } t ? Enum.Parse<Terrain>(t, true) : Terrain.Unknown,
        Near = V("near") is { } n ? float.Parse(n, System.Globalization.CultureInfo.InvariantCulture) : 0.6f,
        Features = V("features") is { } f ? f.Split('|').Select(x => Enum.Parse<Feature>(x, true)).Aggregate(Feature.None, (a, b) => a | b) : Feature.None,
        Sibling = V("sibling") is { } sb ? int.Parse(sb) : 0,
        Siblings = V("siblings") is { } ss ? int.Parse(ss) : 1,
        Salt = V("salt") is { } sl ? uint.Parse(sl) : 0,
        Sea = V("sea") == "1",
    };
}
var gens = typeof(AreaArtGenerator).Assembly.GetTypes()
    .Where(t => !t.IsAbstract && typeof(AreaArtGenerator).IsAssignableFrom(t))
    .Select(t => (AreaArtGenerator)Activator.CreateInstance(t))
    .Where(g => g is SignSheet ? args.Length > 2 && args[2].Contains("SignSheet") : filter.IsMatch(g.Name))
    .OrderBy(g => g.Name)
    .ToArray();

foreach (var g in gens) g.Generate(999, sizes[0].W, sizes[0].H, Tod.Day); // warm the JIT

var json = new StringBuilder("[");
bool first = true;
var slow = new List<string>();
foreach (var (W, H) in sizes)
foreach (var g in gens)
foreach (var seed in seeds)
foreach (var hour in hours)
{
    var times = new List<double>();
    Art art = null;
    for (int r = 0; r < 3; r++)
    {
        var sw = Stopwatch.StartNew();
        art = g.Generate(seed, W, H, hour, around, cover);
        times.Add(sw.Elapsed.TotalMilliseconds);
    }
    times.Sort();
    double ms = times[1];
    // The game draws a picture on the main thread as a scene opens: 60 ms was the limit at 80x40,
    // 200 at the 160x80 the game now draws (most take 40-110 ms there, the slowest about 165).
    if (ms > (W * H <= 3200 ? 60 : 200)) slow.Add($"{g.Name} {seed} {hour} {ms:F0} ms");
    Console.WriteLine($"{W}x{H} {g.Name,-14} seed {seed,3} {hour,-5} {ms,6:F1} ms  {art.Caption}");

    var pal = new Dictionary<uint, int>();
    var palList = new List<string>();
    int Idx(uint col)
    {
        if (!pal.TryGetValue(col, out int i)) { i = palList.Count; pal[col] = i; palList.Add(col.ToString("x6")); }
        return i;
    }
    var fg = new int[art.G.Length]; var bg = new int[art.G.Length];
    for (int i = 0; i < art.G.Length; i++) { fg[i] = Idx(art.Fg[i]); bg[i] = Idx(art.Bg[i]); }
    if (!first) json.Append(',');
    first = false;
    json.Append($"{{\"set\":\"gallery\",\"size\":\"{W}×{H}\",\"area\":\"{g.Name}\",\"seed\":{seed},\"hour\":\"{hour.ToString().ToLower()}\",\"caption\":{System.Text.Json.JsonSerializer.Serialize(art.Caption)},\"ms\":{ms:F1},\"w\":{art.W},\"h\":{art.H},");
    json.Append("\"g\":").Append(System.Text.Json.JsonSerializer.Serialize(new string(art.G))).Append(',');
    json.Append("\"pal\":[").Append(string.Join(',', palList.Select(s => $"\"{s}\""))).Append("],");
    json.Append("\"fg\":[").Append(string.Join(',', fg)).Append("],");
    json.Append("\"bg\":[").Append(string.Join(',', bg)).Append("]}");
    json.Append('\n');
}
json.Append(']');

File.WriteAllText(Path.ChangeExtension(outPath, ".json"), json.ToString());
if (outPath.EndsWith(".html"))
{
    string template = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "gallery.template.html"));
    string before = beforePath != null && File.Exists(beforePath) ? File.ReadAllText(beforePath) : "[]";
    File.WriteAllText(outPath, template.Replace("/*DATA*/[]", json.ToString()).Replace("/*BEFORE*/[]", before));
}
Console.WriteLine($"{gens.Length} generators; wrote {outPath}");
if (slow.Count > 0) Console.WriteLine("slow: " + string.Join("; ", slow));
