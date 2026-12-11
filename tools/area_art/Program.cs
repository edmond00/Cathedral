using System.Diagnostics;
using System.Text;
using AreaArt;

// dotnet run -- <out.html> [width] [height]
// Generates every PoC area at several seeds, times each one, and writes a self-contained gallery.

string outPath = args.Length > 0 ? args[0] : "gallery.html";
int W = args.Length > 1 ? int.Parse(args[1]) : 80;
int H = args.Length > 2 ? int.Parse(args[2]) : 40;

AreaArtGenerator[] gens = { new CliffArt(), new CropArt(), new ThicketArt(), new BakeryArt(), new BedroomArt(), new TunnelArt() };
uint[] seeds = { 1, 2, 3, 4, 6, 9, 15, 20 };

// Warm the JIT so the timings measure the generator, not the first compile.
foreach (var g in gens) g.Generate(999, W, H);

var json = new StringBuilder("[");
bool first = true;
foreach (var g in gens)
{
    foreach (var seed in seeds)
    {
        var times = new List<double>();
        Art art = null;
        for (int r = 0; r < 5; r++)
        {
            var sw = Stopwatch.StartNew();
            art = g.Generate(seed, W, H);
            times.Add(sw.Elapsed.TotalMilliseconds);
        }
        times.Sort();
        double ms = times[2];
        Console.WriteLine($"{g.Name,-8} seed {seed,3}  {ms,6:F1} ms  {art.Caption}");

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
        json.Append($"{{\"area\":\"{g.Name}\",\"seed\":{seed},\"caption\":\"{art.Caption}\",\"ms\":{ms:F1},\"w\":{art.W},\"h\":{art.H},");
        json.Append("\"g\":").Append(System.Text.Json.JsonSerializer.Serialize(new string(art.G))).Append(',');
        json.Append("\"pal\":[").Append(string.Join(',', palList.Select(s => $"\"{s}\""))).Append("],");
        json.Append("\"fg\":[").Append(string.Join(',', fg)).Append("],");
        json.Append("\"bg\":[").Append(string.Join(',', bg)).Append("]}");
        json.Append('\n');
    }
}
json.Append(']');

string template = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "gallery.template.html"));
File.WriteAllText(outPath, template.Replace("/*DATA*/[]", json.ToString()));
Console.WriteLine($"wrote {outPath}");
