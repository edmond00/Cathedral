using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Cathedral.Game.AreaArt;
using Cathedral.Game.PortraitArt;
using Cathedral.Game.PortraitArt.Bestiary;

// The gallery and timing harness for the portraits. Writes the area tool's JSON, for tools/area_art/sheet.py.
//
// dotnet run -c Release -- human <out.json> <spec> [seeds=1-8]
//   spec: sex=F,age=adult,skin=bronze,eyes=golden,hair=black,shape=curly,eyeshape=almond,role=military
//   — a key left out (or `*`) is drawn per seed; `role=*` cycles the eight walks of life; `garb=<Headgear>` asks for one;
//     `with=<Gesture|Trinket>` (Staff, Sign...) draws only the seeds that hold or wear it.
// dotnet run -c Release -- plate <out.json> <spec> [seeds=1-8]
//   The species box's ethnographic plate (no role, no garb), captioned PL. <n>.
// dotnet run -c Release -- beast <out.json> <kind|all> [seeds=1-4]
// dotnet run -c Release -- frames <out.json> <spec|kind> [seed=1]
//   The loading frames of one portrait, in order, then the final picture.
// dotnet run -c Release -- profile - <spec|kind> [seeds=1-8]
//   What each stage of the draw costs, averaged over the seeds (`plate` in the spec draws plates).

string mode = args.Length > 0 ? args[0] : "human";
string outPath = args.Length > 1 ? args[1] : "portraits.json";
string spec = args.Length > 2 ? args[2] : "";
int[] seeds = Seeds(args.Length > 3 ? args[3] : mode == "beast" ? "1-4" : mode == "frames" ? "1" : "1-8");

var json = new StringBuilder("[");
bool first = true;
double total = 0, worst = 0; int count = 0;

void Add(string title, string sub, Art art, double ms)
{
    total += ms; worst = Math.Max(worst, ms); count++;
    if (!first) json.Append(',');
    first = false;
    json.Append(Emit(title, sub, art, ms));
}

switch (mode)
{
    case "human":
    case "plate":
        for (int i = 0; i < seeds.Length; i++)
        {
            int s = seeds[i];
            var a = ArgsOf(spec, s, i);
            if (With(spec) is { } with && !Sitters.Holds(a, (uint)s, with)) continue;
            var plate = mode == "plate" ? new Plate { Number = s, Caption = "PEOPLE " + s } : null;
            var sw = Stopwatch.StartNew();
            var art = Sitters.Draw(a, (uint)s, plate);
            Add($"#{s} {a.Role?.ToString() ?? "-"}", Describe(a), art, sw.Elapsed.TotalMilliseconds);
        }
        break;
    case "beast":
        var kinds = spec is "" or "all" ? Enum.GetValues<Kind>() : new[] { Enum.Parse<Kind>(spec, true) };
        foreach (var k in kinds)
            foreach (int s in seeds)
            {
                var sw = Stopwatch.StartNew();
                var art = Beasts.Draw(k, (uint)s);
                Add($"{k} #{s}", "", art, sw.Elapsed.TotalMilliseconds);
            }
        break;
    case "frames":
    {
        int s = seeds[0];
        var frames = new List<(Art art, double ms)>();
        var sw = Stopwatch.StartNew();
        void On(Art f) { lock (frames) frames.Add((f, sw.Elapsed.TotalMilliseconds)); }
        Art fin = Enum.TryParse<Kind>(spec, true, out var kind)
            ? Beasts.Draw(kind, (uint)s, On)
            : Sitters.Draw(ArgsOf(spec, s, 0), (uint)s, null, On);
        double end = sw.Elapsed.TotalMilliseconds;
        foreach (var (f, ms) in frames) Add($"frame {f.Caption}", $"{ms:F0} ms", f, 0);
        Add("final", $"{end:F0} ms", fin, end);
        break;
    }
    case "profile":
    {
        // what each stage costs, summed over the seeds: <spec> as for human, or a beast's kind
        var tm = new Timings();
        var sw = Stopwatch.StartNew();
        bool beast = Enum.TryParse<Kind>(spec, true, out var bk);
        foreach (int s in seeds)
        {
            if (beast) Beasts.Draw(bk, (uint)s, null, null, tm);
            else Sitters.Draw(ArgsOf(spec, s, 0), (uint)s, spec.Contains("plate") ? new Plate { Number = 1, Caption = "P" } : null, null, null, tm);
        }
        double wall = sw.Elapsed.TotalMilliseconds / seeds.Length;
        foreach (var (k, ms) in tm.Ms.OrderByDescending(kv => kv.Value)) Console.WriteLine($"  {k,-20} {ms / seeds.Length,8:F0} ms");
        Console.WriteLine($"  {"(wall)",-20} {wall,8:F0} ms a portrait");
        return 0;
    }
    default:
        Console.Error.WriteLine("modes: human, plate, beast, frames, profile");
        return 1;
}

json.Append(']');
File.WriteAllText(outPath, json.ToString());
Console.WriteLine($"{count} portraits, {total / Math.Max(1, count):F0} ms each, slowest {worst:F0} ms; wrote {outPath}");
return 0;

static HumanArgs ArgsOf(string spec, int seed, int index)
{
    var kv = spec.Split(',', StringSplitOptions.RemoveEmptyEntries)
        .Select(p => p.Split('=', 2)).Where(p => p.Length == 2)
        .ToDictionary(p => p[0].Trim().ToLowerInvariant(), p => p[1].Trim());
    var rng = new Cathedral.Game.PortraitArt.Rng((ulong)seed * 7919 + 13);
    T Pick<T>(string key) where T : struct, Enum
    {
        if (kv.TryGetValue(key, out var v) && v != "*") return Enum.Parse<T>(v, true);
        var all = Enum.GetValues<T>();
        return all[rng.Integers(0, all.Length)];
    }
    var a = new HumanArgs(Pick<Sex>("sex"), Pick<AgeBand>("age"), Pick<SkinColor>("skin"), Pick<EyeColor>("eyes"),
        Pick<HairColor>("hair"), Pick<HairShape>("shape"), Pick<EyeShape>("eyeshape"));
    Role? role = null;
    if (kv.TryGetValue("role", out var r))
        role = r == "*" ? Enum.GetValues<Role>()[index % Enum.GetValues<Role>().Length] : Enum.Parse<Role>(r, true);
    Headgear? garb = kv.TryGetValue("garb", out var g) && g != "*" ? Enum.Parse<Headgear>(g, true) : null;
    return a with { Role = role, Garb = garb, Greying = true };
}

static string With(string spec) => spec.Split(',').FirstOrDefault(p => p.StartsWith("with="))?[5..];

static string Describe(HumanArgs a) =>
    $"{a.Sex} {a.Age} {a.Skin} {a.Eyes} {a.Hair} {a.HairShape} {a.EyeShape}".ToLowerInvariant();

static int[] Seeds(string s)
{
    var list = new List<int>();
    foreach (var part in s.Split(','))
        if (part.Contains('-')) { var ab = part.Split('-').Select(int.Parse).ToArray(); for (int i = ab[0]; i <= ab[1]; i++) list.Add(i); }
        else list.Add(int.Parse(part));
    return list.ToArray();
}

static string Emit(string title, string sub, Art art, double ms)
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
    j.Append($"{{\"area\":{JsonSerializer.Serialize(title)},\"seed\":0,\"hour\":\"\",");
    j.Append($"\"caption\":{JsonSerializer.Serialize(sub)},\"ms\":{ms:F0},\"w\":{art.W},\"h\":{art.H},");
    j.Append("\"g\":").Append(JsonSerializer.Serialize(new string(art.G))).Append(',');
    j.Append("\"pal\":[").Append(string.Join(',', palList.Select(s => $"\"{s}\""))).Append("],");
    j.Append("\"fg\":[").Append(string.Join(',', fg)).Append("],");
    j.Append("\"bg\":[").Append(string.Join(',', bg)).Append("]}\n");
    return j.ToString();
}
