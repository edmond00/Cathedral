using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Cathedral.Game.AreaArt;
using MindArtTool;

// dotnet run -c Release -- <out.json> [size=80x60] [minds=.] [frames=emblem,vision,lancet,folio,shards,tunnel,inkblot,aura,pyre,shadow,plinth]
// Draws the trial's minds in each frame and writes them in the area tool's JSON (for sheet.py and
// tools/mind_art/mock.py). The pictures are fixed: one mind, one picture, whatever the run.
// A frame may name a look: `emblem:2` draws every mind as the third emblem shape, `folio:all` in
// every page; without one each mind takes its own. The look drawn is in the JSON's "look".

string outPath = args.Length > 0 ? args[0] : "minds.json";
var size = (args.Length > 1 ? args[1] : "80x60").Split('x').Select(int.Parse).ToArray();
var filter = new Regex(args.Length > 2 ? args[2] : ".", RegexOptions.IgnoreCase);
int Looks(Frame f) => f switch { Frame.Emblem => 6, Frame.Lancet => 4, Frame.Folio => 4, Frame.Tunnel => 4, Frame.Inkblot => 2, Frame.Aura => 3, Frame.Pyre => 4, Frame.Shadow => 4, Frame.Plinth => 4, _ => 1 };
var frames = (args.Length > 3 ? args[3] : "emblem,vision,lancet,folio,shards,tunnel,inkblot,aura,pyre,shadow,plinth").Split(',').SelectMany(spec =>
{
    var parts = spec.Split(':');
    var f = Enum.Parse<Frame>(parts[0], true);
    if (parts.Length == 1) return new[] { (f, -1) };
    if (parts[1] == "all") return Enumerable.Range(0, Looks(f)).Select(i => (f, i)).ToArray();
    return new[] { (f, int.Parse(parts[1])) };
}).ToArray();

var json = new StringBuilder("[");
bool first = true;
foreach (var m in Minds.All.Where(m => filter.IsMatch(m.Id)))
foreach (var (f, look) in frames)
{
    var sw = Stopwatch.StartNew();
    var art = Frames.Draw(m, f, size[0], size[1], out string lookName, look);
    double ms = sw.Elapsed.TotalMilliseconds;
    Console.WriteLine($"{m.Id,-20} {f,-7} {ms,6:F0} ms  {lookName}");
    string frameKey = f.ToString().ToLower() + (look >= 0 ? $"-{look}" : "");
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
    json.Append($"{{\"area\":{JsonSerializer.Serialize(m.Name)},\"id\":\"{m.Id}\",\"frame\":\"{frameKey}\",\"look\":{JsonSerializer.Serialize(lookName)},\"seed\":0,\"hour\":\"{frameKey}\",");
    json.Append($"\"caption\":{JsonSerializer.Serialize(m.Persona)},\"sample\":{JsonSerializer.Serialize(m.Sample)},\"ms\":{ms:F0},\"w\":{art.W},\"h\":{art.H},");
    json.Append("\"g\":").Append(JsonSerializer.Serialize(new string(art.G))).Append(',');
    json.Append("\"pal\":[").Append(string.Join(',', palList.Select(s => $"\"{s}\""))).Append("],");
    json.Append("\"fg\":[").Append(string.Join(',', fg)).Append("],");
    json.Append("\"bg\":[").Append(string.Join(',', bg)).Append("]}\n");
}
json.Append(']');
File.WriteAllText(outPath, json.ToString());
Console.WriteLine($"wrote {outPath}");
