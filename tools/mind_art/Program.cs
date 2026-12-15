using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Cathedral.Game.AreaArt;
using Cathedral.Game.MindArt;

// dotnet run -c Release -- <out.json> [size=80x60] [minds=.] [frames=emblem,vision,lancet,folio,shards,tunnel,inkblot,aura,pyre,shadow,plinth]
// Draws the minds drawn by hand in each frame and writes them in the area tool's JSON (for
// tools/area_art/sheet.py). The pictures are fixed: one mind, one picture, whatever the run.
// A frame may name a look: `emblem:2` draws every mind as the third emblem shape, `folio:all` in
// every page; without one each mind takes its own. The look drawn is in the JSON's "look".

if (args.Length > 0 && args[0] == "ids")
{
    // dotnet run -c Release -- ids <id,id,...> [size=80x60]
    // Draws any ids as the game would, a mind of the table or not (an implement's `item:<id>` takes
    // the fallback sigil), and prints the time each took: the check for an id no table names.
    var iSize = (args.Length > 2 ? args[2] : "80x60").Split('x').Select(int.Parse).ToArray();
    foreach (var id in args[1].Split(',', StringSplitOptions.RemoveEmptyEntries))
    {
        Console.Write($"{id}: ");
        var m = Minds.For(id, id);
        Console.Write($"{m.Frame} … ");
        var sw = Stopwatch.StartNew();
        Frames.Draw(m, m.Frame, iSize[0], iSize[1], out string iLook);
        Console.WriteLine($"{sw.Elapsed.TotalMilliseconds:F0} ms ({iLook})");
    }
    return;
}

if (args.Length > 0 && args[0] == "symbols")
{
    // dotnet run -c Release -- symbols <out.json> [cells=32] [filter=.] [main=gold] [accent=purple]
    // Every symbol alone on a plain dark ground, at about the size it has beside another in a picture.
    string sOut = args[1];
    int cells = args.Length > 2 ? int.Parse(args[2]) : 32;
    var sFilter = new Regex(args.Length > 3 ? args[3] : ".", RegexOptions.IgnoreCase);
    var main = args.Length > 4 ? Enum.Parse<Hue>(args[4], true) : Hue.Gold;
    var accent = args.Length > 5 ? Enum.Parse<Hue>(args[5], true) : Hue.Purple;
    var sJson = new StringBuilder("[");
    bool sFirst = true;
    foreach (Sym sym in Enum.GetValues<Sym>())
    {
        if (sym == Sym.None || !sFilter.IsMatch(sym.ToString())) continue;
        var def = Symbols.Of(sym);
        if (def == null) { Console.WriteLine($"{sym,-12} NOT DRAWN"); continue; }
        var sw = Stopwatch.StartNew();
        var c = new Canvas(cells, cells, (uint)sym * 2654435761u);
        var v = new V(c, Frame.Vision) { Main = main, Accent = accent, Cx = cells / 2f, Cy = cells / 2f, S = cells * 0.44f };
        byte g = v.Mat("ground", MRamps.Dots, Edge.None, 0, 0.5f);
        v.Field(g, (u, w) => 0.5f + 0.5f * MathF.Sin(u * 9) * MathF.Sin(w * 9), Hue.Grey, 0.04f, 0.14f);
        v.BeginMotif();
        def.Draw(new Pen(v, new Dictionary<Role, byte>()));
        v.Halo(1.5f, 0.8f);
        var art = Converter.Convert(c, new Converter.Grit { GlitchBands = 0, Tear = 0, Corrupt = 0, Dropout = 0 }, sym.ToString());
        double ms = sw.Elapsed.TotalMilliseconds;
        if (!sFirst) sJson.Append(',');
        sFirst = false;
        sJson.Append(Emit(sym.ToString(), sym.ToString(), "symbol", def.Kind.ToString(), "", "", ms, art));
    }
    sJson.Append(']');
    File.WriteAllText(sOut, sJson.ToString());
    Console.WriteLine($"wrote {sOut}");
    return;
}

if (args.Length > 0 && args[0] == "sigils")
{
    // dotnet run -c Release -- sigils <out.json> <spec;spec;...> [size=80x60]
    // spec = A[+B]:Ground:main:accent:frame — a sigil drawn as the table would draw it, for trials.
    string gOut = args[1];
    var gSize = (args.Length > 3 ? args[3] : "80x60").Split('x').Select(int.Parse).ToArray();
    var gJson = new StringBuilder("[");
    bool gFirst = true;
    foreach (var spec in args[2].Split(';', StringSplitOptions.RemoveEmptyEntries))
    {
        var p = spec.Split(':');
        var syms = p[0].Split('+');
        var sg = new Sigil(Enum.Parse<Sym>(syms[0], true), syms.Length > 1 ? Enum.Parse<Sym>(syms[1], true) : Sym.None,
            Enum.Parse<Ground>(p[1], true), Enum.Parse<Hue>(p[2], true), Enum.Parse<Hue>(p[3], true), Enum.Parse<Frame>(p[4], true));
        var m = Sigils.Recipe(spec, p[0], sg);
        var sw = Stopwatch.StartNew();
        var art = Frames.Draw(m, sg.Frame, gSize[0], gSize[1], out string lookName);
        double ms = sw.Elapsed.TotalMilliseconds;
        Console.WriteLine($"{spec,-50} {ms,6:F0} ms  {Sigils.CompositionOf(sg.A, sg.B)}");
        if (!gFirst) gJson.Append(',');
        gFirst = false;
        gJson.Append(Emit(p[0], spec, sg.Frame.ToString().ToLower(), lookName, $"{sg.Ground} · {Sigils.CompositionOf(sg.A, sg.B)}", "", ms, art));
    }
    gJson.Append(']');
    File.WriteAllText(gOut, gJson.ToString());
    Console.WriteLine($"wrote {gOut}");
    return;
}

if (args.Length > 0 && args[0] == "table")
{
    // dotnet run -c Release -- table <out.json> [size=80x60] [ids=.] [minds.tsv]
    // Every mind in the frame it is shown in: the bespoke recipes and the table's sigils. minds.tsv
    // (id, name, means, offices, affinities) gives the names and the gallery's captions.
    string tOut = args[1];
    var tSize = (args.Length > 2 ? args[2] : "80x60").Split('x').Select(int.Parse).ToArray();
    var tFilter = new Regex(args.Length > 3 ? args[3] : ".", RegexOptions.IgnoreCase);
    var info = new Dictionary<string, string[]>();
    if (args.Length > 4)
        foreach (var line in File.ReadAllLines(args[4])) { var f = line.Split('\t'); info[f[0]] = f; }
    var all = Minds.All.Select(m => m.Id).Concat(MindTable.All.Keys).Distinct().OrderBy(x => x).Where(x => tFilter.IsMatch(x)).ToList();
    var tJson = new StringBuilder("[");
    bool tFirst = true;
    double total = 0, worst = 0; string worstId = "";
    foreach (var id in all)
    {
        var f = info.TryGetValue(id, out var row) ? row : new[] { id, id, "", "", "" };
        var m = Minds.For(id, f[1]);
        var sw = Stopwatch.StartNew();
        var art = Frames.Draw(m, m.Frame, tSize[0], tSize[1], out string lookName);
        double ms = sw.Elapsed.TotalMilliseconds;
        total += ms; if (ms > worst) { worst = ms; worstId = id; }
        string what = MindTable.All.TryGetValue(id, out var sg)
            ? $"{sg.A}{(sg.B == Sym.None ? "" : " + " + sg.B)} · {sg.Ground} · {Sigils.CompositionOf(sg.A, sg.B)}"
            : "drawn by hand";
        if (!tFirst) tJson.Append(',');
        tFirst = false;
        tJson.Append(Emit(f[1], id, m.Frame.ToString().ToLower(), lookName, f[2], $"{what}|{f[4]}", ms, art));
    }
    tJson.Append(']');
    File.WriteAllText(tOut, tJson.ToString());
    Console.WriteLine($"{all.Count} minds, {total / Math.Max(1, all.Count):F0} ms each, slowest {worstId} {worst:F0} ms; wrote {tOut}");
    return;
}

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
    if (!first) json.Append(',');
    first = false;
    json.Append(Emit(m.Name, m.Id, frameKey, lookName, m.Persona, m.Sample, ms, art));
}
json.Append(']');
File.WriteAllText(outPath, json.ToString());
Console.WriteLine($"wrote {outPath}");

static string Emit(string name, string id, string frameKey, string look, string caption, string sample, double ms, Art art)
{
    var pal = new Dictionary<uint, int>();
    var palList = new List<string>();
    int Idx(uint col)
    {
        if (!pal.TryGetValue(col, out int i)) { i = palList.Count; pal[col] = i; palList.Add(col.ToString("x6")); }
        return i;
    }
    var fg = art.Fg.Select(Idx).ToArray();
    var bg = art.Bg.Select(Idx).ToArray();
    var j = new StringBuilder();
    j.Append($"{{\"area\":{JsonSerializer.Serialize(name)},\"id\":\"{id}\",\"frame\":\"{frameKey}\",\"look\":{JsonSerializer.Serialize(look)},\"seed\":0,\"hour\":\"{frameKey}\",");
    j.Append($"\"caption\":{JsonSerializer.Serialize(caption)},\"sample\":{JsonSerializer.Serialize(sample)},\"ms\":{ms:F0},\"w\":{art.W},\"h\":{art.H},");
    j.Append("\"g\":").Append(JsonSerializer.Serialize(new string(art.G))).Append(',');
    j.Append("\"pal\":[").Append(string.Join(',', palList.Select(s => $"\"{s}\""))).Append("],");
    j.Append("\"fg\":[").Append(string.Join(',', fg)).Append("],");
    j.Append("\"bg\":[").Append(string.Join(',', bg)).Append("]}\n");
    return j.ToString();
}
