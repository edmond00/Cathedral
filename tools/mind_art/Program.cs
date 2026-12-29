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
    // spec = Symbol[+Symbol]:Ground:main:accent:frame[:look|all] — a sigil drawn as the table would draw
    // it, for trials (two long symbols joined by + are crossed); a look number draws that look of the
    // frame, `all` every look.
    string gOut = args[1];
    var gSize = (args.Length > 3 ? args[3] : "80x60").Split('x').Select(int.Parse).ToArray();
    var gJson = new StringBuilder("[");
    bool gFirst = true;
    foreach (var spec in args[2].Split(';', StringSplitOptions.RemoveEmptyEntries))
    {
        var p = spec.Split(':');
        var syms = p[0].Split('+');
        var sg = new Sigil(Enum.Parse<Sym>(syms[0], true), Enum.Parse<Ground>(p[1], true), Enum.Parse<Hue>(p[2], true), Enum.Parse<Hue>(p[3], true), Enum.Parse<Frame>(p[4], true),
            Cross: syms.Length > 1 ? Enum.Parse<Sym>(syms[1], true) : Sym.None);
        int[] looks = p.Length < 6 ? new[] { -1 } : p[5] == "all" ? Enumerable.Range(0, Frames.Looks(sg.Frame)).ToArray() : new[] { int.Parse(p[5]) };
        foreach (int look in looks)
        {
            var m = Sigils.Recipe(spec, syms[0], sg);
            var sw = Stopwatch.StartNew();
            var art = Frames.Draw(m, sg.Frame, gSize[0], gSize[1], out string lookName, look);
            double ms = sw.Elapsed.TotalMilliseconds;
            Console.WriteLine($"{spec,-50} {look,3} {ms,6:F0} ms  {lookName}");
            if (!gFirst) gJson.Append(',');
            gFirst = false;
            gJson.Append(Emit(p[0], spec, sg.Frame.ToString().ToLower() + (look >= 0 ? $"-{look}" : ""), lookName, $"{sg.Ground}", "", ms, art));
        }
    }
    gJson.Append(']');
    File.WriteAllText(gOut, gJson.ToString());
    Console.WriteLine($"wrote {gOut}");
    return;
}

if (args.Length > 0 && args[0] is "iconography" or "historical")
{
    // dotnet run -c Release -- iconography <out.json> [kinds=all]
    // dotnet run -c Release -- historical <out.json> [kinds=all] [stances=all]
    // The pictures of the minds of history: an iconography of each kind of subject, or an opinion of
    // each kind in both settings of each stance.
    bool opinions = args[0] == "historical";
    string iOut = args[1];
    var kinds = args.Length > 2 && args[2] != "all" ? args[2].Split(',').Select(k => Enum.Parse<IconSubject>(k, true)).ToArray() : Enum.GetValues<IconSubject>();
    var stances = args.Length > 3 && args[3] != "all" ? args[3].Split(',').Select(k => Enum.Parse<OpinionStance>(k, true)).ToArray() : Enum.GetValues<OpinionStance>();
    var sheet = new List<(string Name, MindRecipe Recipe)>();
    foreach (var k in kinds)
    {
        string title = SampleTitle(k, 0);
        if (!opinions) { sheet.Add(($"{k}", IconographyArt.Recipe($"iconography:w.e{(int)k * 31}", $"Iconography of {title}", k, "", title))); continue; }
        foreach (var st in stances)
            for (int at = 0; at < 2; at++)
            {
                string of = title.StartsWith("the ") && title.Contains(" of ") ? title[(title.IndexOf(" of ") + 4)..] : title;
                string word = st switch { OpinionStance.Praise => "Exaltation", OpinionStance.Blame => "Indictment", OpinionStance.Grief => "Threnody", _ => "Burlesque" };
                sheet.Add(($"{k} · {st} {at}", HistoricalArt.Recipe($"historical:w.e{(int)k * 31 + at}:{st}", $"{word} of {of}", k, st, "", at)));
            }
    }
    var iJson = new StringBuilder("[");
    for (int i = 0; i < sheet.Count; i++)
    {
        var m = sheet[i].Recipe;
        var sw = Stopwatch.StartNew();
        var art = Frames.Draw(m, m.Frame, 80, 60, out string lookName);
        if (i > 0) iJson.Append(',');
        iJson.Append(Emit(sheet[i].Name, m.Id, m.Frame.ToString().ToLower(), lookName, "", "", sw.Elapsed.TotalMilliseconds, art));
    }
    iJson.Append(']');
    File.WriteAllText(iOut, iJson.ToString());
    Console.WriteLine($"wrote {iOut}");
    return;
}

if (args.Length > 0 && args[0] == "footprint")
{
    // dotnet run -c Release -- footprint [ids=.] [size=80x60]
    // How much of each picture its motif holds, smallest first: the cells the symbol's own materials
    // cover once the frame is done with them, and the box round them. A motif that holds a few dozen
    // cells is one nobody can read; this is where to look for them.
    var fFilter = new Regex(args.Length > 1 ? args[1] : ".", RegexOptions.IgnoreCase);
    var fSize = (args.Length > 2 ? args[2] : "80x60").Split('x').Select(int.Parse).ToArray();
    var rows = new List<(string id, string frame, string sym, double cells, int bw, int bh)>();
    foreach (var id in MindTable.All.Keys.Where(x => fFilter.IsMatch(x)).OrderBy(x => x))
    {
        var m = Minds.For(id, id);
        var inner = m.Motif;
        V seen = null; int from = 0, to = 0;
        m.Motif = v => { seen = v; from = v.C.Mats.Count; inner(v); to = v.C.Mats.Count; };
        Frames.Draw(m, m.Frame, fSize[0], fSize[1], out _);
        if (seen == null) continue;
        var c = seen.C;
        int n = 0, x0 = int.MaxValue, y0 = int.MaxValue, x1 = -1, y1 = -1;
        for (int i = 0; i < c.Px.Length; i++)
        {
            int mm = c.Px[i].M;
            if (mm < from || mm >= to) continue;
            n++;
            int x = i % c.PW, y = i / c.PW;
            x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y);
        }
        double cells = n / (double)(Canvas.S * Canvas.S);
        rows.Add((id, m.Frame.ToString(), MindTable.All[id].Symbol.ToString(), cells,
            n == 0 ? 0 : (x1 - x0) / Canvas.S + 1, n == 0 ? 0 : (y1 - y0) / Canvas.S + 1));
    }
    foreach (var r in rows.OrderBy(r => r.cells))
        Console.WriteLine($"{r.cells,7:F0} cells  {r.bw,3}x{r.bh,-3} {r.frame,-10} {r.sym,-12} {r.id}");
    return;
}

if (args.Length > 0 && args[0] == "table")
{
    // dotnet run -c Release -- table <out.json> [size=80x60] [ids=.] [minds.tsv]
    // Every mind in the frame it is shown in: the bespoke recipes and the table's sigils. minds.tsv
    // (id, name, means, offices, affinities[, class, menu description]) gives the names, the gallery's captions
    // and the words of a sigil's page (without the seventh column a page holds no words).
    string tOut = args[1];
    var tSize = (args.Length > 2 ? args[2] : "80x60").Split('x').Select(int.Parse).ToArray();
    var tFilter = new Regex(args.Length > 3 ? args[3] : ".", RegexOptions.IgnoreCase);
    var info = new Dictionary<string, string[]>();
    if (args.Length > 4)
        foreach (var line in File.ReadAllLines(args[4])) { var f = line.Split('\t'); info[f[0]] = f; }
    var all = Minds.All.Concat(Minds.Works).Select(m => m.Id).Concat(MindTable.All.Keys).Distinct().OrderBy(x => x).Where(x => tFilter.IsMatch(x)).ToList();
    // MIND_LOOK=folio:2 draws every mind of that frame in that look instead of its own: a trial of a
    // look no mind is given yet, on the minds that would take it.
    var forced = (Environment.GetEnvironmentVariable("MIND_LOOK") ?? "").Split(':');
    Frame? forcedFrame = forced.Length == 2 && Enum.TryParse<Frame>(forced[0], true, out var ff) ? ff : null;
    int forcedLook = forcedFrame != null ? int.Parse(forced[1]) : -1;
    var tJson = new StringBuilder("[");
    bool tFirst = true;
    double total = 0, worst = 0; string worstId = "";
    foreach (var id in all)
    {
        var f = info.TryGetValue(id, out var row) ? row : new[] { id, id, "", "", "" };
        var m = Minds.For(id, f[1], f.Length > 6 ? f[6] : null);   // a seventh column: the menu description
        var sw = Stopwatch.StartNew();
        var art = Frames.Draw(m, m.Frame, tSize[0], tSize[1], out string lookName, m.Frame == forcedFrame ? forcedLook : -1);
        double ms = sw.Elapsed.TotalMilliseconds;
        total += ms; if (ms > worst) { worst = ms; worstId = id; }
        string what = MindTable.All.TryGetValue(id, out var sg)
            ? $"{sg.Symbol}{(sg.Cross != Sym.None ? $" × {sg.Cross}" : "")} · {sg.Ground}"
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
var frames = (args.Length > 3 ? args[3] : "emblem,vision,lancet,folio,shards,tunnel,inkblot,aura,pyre,shadow,plinth").Split(',').SelectMany(spec =>
{
    var parts = spec.Split(':');
    var f = Enum.Parse<Frame>(parts[0], true);
    if (parts.Length == 1) return new[] { (f, -1) };
    if (parts[1] == "all") return Enumerable.Range(0, Frames.Looks(f)).Select(i => (f, i)).ToArray();
    return new[] { (f, int.Parse(parts[1])) };
}).ToArray();

var json = new StringBuilder("[");
bool first = true;
// The hand-drawn minds, and the table's sigils whose id the filter names: a mind tried in other frames.
var tried = Minds.All.Where(m => filter.IsMatch(m.Id))
    .Concat(MindTable.All.Keys.Where(id => filter.IsMatch(id) && !Minds.All.Any(b => b.Id == id)).OrderBy(id => id).Select(id => Minds.For(id, id)));
foreach (var m in tried)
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

// A made-up subject's name for the iconography mode, the length the world's history gives them: short,
// long, and long enough to be broken over two lines and cut.
static string SampleTitle(IconSubject k, int i) => k switch
{
    IconSubject.Battle   => i % 2 == 0 ? "the Battle of Hollowmere" : "the Battle of the Ford of Saint Wendreda's Mill",
    IconSubject.Death    => i % 2 == 0 ? "the Death of Isolde" : "the Death of Aldric Warrenby, Lord of the Seven Marches",
    IconSubject.Crowning => "the Crowning of Aedric",
    IconSubject.Wedding  => "the Wedding of Cynewulph Fairbourne and Ethelwyn Marrowgate",
    IconSubject.Person   => i % 2 == 0 ? "Odo the Usurper" : "Brother Anselm",
    IconSubject.Faith    => "the Proscription of the Beivgreiv Discipline",
    IconSubject.Voyage   => "the Coming of the Ship to Belune",
    _                    => $"the {k} of Vell",
};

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
