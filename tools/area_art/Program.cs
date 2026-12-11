using System.Diagnostics;
using System.Text;
using AreaArt;

// dotnet run -- <out.html> [sizes, e.g. 60x30,80x40] [before.json]
// Generates every PoC area at several seeds and sizes, times each one, and writes a self-contained gallery.

string outPath = args.Length > 0 ? args[0] : "gallery.html";
var sizes = (args.Length > 1 ? args[1] : "60x30,80x40").Split(',')
    .Select(t => t.Split('x')).Select(a => (W: int.Parse(a[0]), H: int.Parse(a[1]))).ToArray();

AreaArtGenerator[] gens = { new CliffArt(), new CropArt(), new ThicketArt(), new BakeryArt(), new BedroomArt(), new TunnelArt() };
uint[] seeds = { 1, 2, 3, 4, 6, 9, 15, 20 };

// Warm the JIT so the timings measure the generator, not the first compile.
foreach (var g in gens) g.Generate(999, sizes[0].W, sizes[0].H);

var json = new StringBuilder("[");
bool first = true;
// Each job: one generator, one seed, maybe one forced hour. "hours" jobs show one place in four lights.
var hourSeeds = new Dictionary<string, uint> { ["Cliff"] = 6, ["Crop"] = 1, ["Thicket"] = 4, ["Bakery"] = 2, ["Bedroom"] = 6 };
var jobs = new List<(AreaArtGenerator g, uint seed, Tod? hour, string set)>();
foreach (var g in gens) foreach (var seed in seeds) jobs.Add((g, seed, null, "gallery"));
foreach (var g in gens.Where(g => g.HasHours))
    foreach (Tod t in new[] { Tod.Dawn, Tod.Day, Tod.Dusk, Tod.Night }) jobs.Add((g, hourSeeds[g.Name], t, "hours"));

// One sky for each kind of daylight, found by scanning seeds: the hatched day-egg is rare by design.
var field = gens.First(g => g.Name == "Crop"); // a flat horizon leaves the whole sky open
foreach (var tag in new[] { "veiled light", "a knot of suns", "hatched day-egg" })
    for (uint sd = 1; sd < 500; sd++)
        if (field.Generate(sd, 60, 30, Tod.Day).Caption.Contains(tag))
        {
            foreach (var t in new[] { Tod.Dawn, Tod.Day, Tod.Dusk }) jobs.Add((field, sd, t, "daylight"));
            break;
        }

foreach (var (W, H) in sizes)
foreach (var (g, seed, hour, set) in jobs)
{
    {
        var times = new List<double>();
        Art art = null;
        for (int r = 0; r < 5; r++)
        {
            var sw = Stopwatch.StartNew();
            art = g.Generate(seed, W, H, hour);
            times.Add(sw.Elapsed.TotalMilliseconds);
        }
        times.Sort();
        double ms = times[2];
        Console.WriteLine($"{W}x{H} {g.Name,-8} seed {seed,3}  {ms,6:F1} ms  {art.Caption}");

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
        json.Append($"{{\"set\":\"{set}\",\"size\":\"{W}×{H}\",\"area\":\"{g.Name}\",\"seed\":{seed},\"caption\":\"{art.Caption}\",\"ms\":{ms:F1},\"w\":{art.W},\"h\":{art.H},");
        json.Append("\"g\":").Append(System.Text.Json.JsonSerializer.Serialize(new string(art.G))).Append(',');
        json.Append("\"pal\":[").Append(string.Join(',', palList.Select(s => $"\"{s}\""))).Append("],");
        json.Append("\"fg\":[").Append(string.Join(',', fg)).Append("],");
        json.Append("\"bg\":[").Append(string.Join(',', bg)).Append("]}");
        json.Append('\n');
    }
}
json.Append(']');

string template = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "gallery.template.html"));
// The raw data goes beside the page, so a later run can show this one as its "before".
File.WriteAllText(Path.ChangeExtension(outPath, ".json"), json.ToString());
string before = args.Length > 2 && File.Exists(args[2]) ? File.ReadAllText(args[2]) : "[]";
File.WriteAllText(outPath, template.Replace("/*DATA*/[]", json.ToString()).Replace("/*BEFORE*/[]", before));
Console.WriteLine($"wrote {outPath}");
