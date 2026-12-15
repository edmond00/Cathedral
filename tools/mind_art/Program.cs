using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Cathedral.Game.AreaArt;
using MindArtTool;

// dotnet run -c Release -- <out.json> [size=80x60] [minds=.] [frames=emblem,vision,lancet,folio,shards]
// Draws the trial's minds in each frame and writes them in the area tool's JSON (for sheet.py and
// tools/mind_art/mock.py). The pictures are fixed: one mind, one picture, whatever the run.

string outPath = args.Length > 0 ? args[0] : "minds.json";
var size = (args.Length > 1 ? args[1] : "80x60").Split('x').Select(int.Parse).ToArray();
var filter = new Regex(args.Length > 2 ? args[2] : ".", RegexOptions.IgnoreCase);
var frames = (args.Length > 3 ? args[3] : "emblem,vision,lancet,folio,shards").Split(',').Select(f => Enum.Parse<Frame>(f, true)).ToArray();

var json = new StringBuilder("[");
bool first = true;
foreach (var m in Minds.All.Where(m => filter.IsMatch(m.Id)))
foreach (var f in frames)
{
    var sw = Stopwatch.StartNew();
    var art = Frames.Draw(m, f, size[0], size[1]);
    double ms = sw.Elapsed.TotalMilliseconds;
    Console.WriteLine($"{m.Id,-20} {f,-7} {ms,6:F0} ms");
    var pal = new Dictionary<uint, int>();
    var palList = new List<string>();
    int Idx(uint col)
    {
        if (!pal.TryGetValue(col, out int i)) { i = palList.Count; pal[col] = i; palList.Add(col.ToString("x6")); }
        return i;
    }
    var fg = art.Fg.Select(Idx).ToArray();
    var bg = art.Bg.Select(Idx).ToArray();
    if (!first) json.Append(',');
    first = false;
    json.Append($"{{\"area\":{JsonSerializer.Serialize(m.Name)},\"id\":\"{m.Id}\",\"frame\":\"{f.ToString().ToLower()}\",\"seed\":0,\"hour\":\"{f.ToString().ToLower()}\",");
    json.Append($"\"caption\":{JsonSerializer.Serialize(m.Persona)},\"sample\":{JsonSerializer.Serialize(m.Sample)},\"ms\":{ms:F0},\"w\":{art.W},\"h\":{art.H},");
    json.Append("\"g\":").Append(JsonSerializer.Serialize(new string(art.G))).Append(',');
    json.Append("\"pal\":[").Append(string.Join(',', palList.Select(s => $"\"{s}\""))).Append("],");
    json.Append("\"fg\":[").Append(string.Join(',', fg)).Append("],");
    json.Append("\"bg\":[").Append(string.Join(',', bg)).Append("]}\n");
}
json.Append(']');
File.WriteAllText(outPath, json.ToString());
Console.WriteLine($"wrote {outPath}");
