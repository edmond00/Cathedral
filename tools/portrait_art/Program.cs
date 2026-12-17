using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Cathedral.Game.AreaArt;
using Cathedral.Game.PortraitArt;

// dotnet run -c Release -- human <out.json> <spec> [seeds=1-8] [size=80x80]
//   spec: sex=F,age=adult,skin=bronze,eyes=golden,hair=black,shape=curly,eyeshape=almond — a key left out
//   (or `*`) is drawn per seed. Writes the area tool's JSON, for tools/area_art/sheet.py.
// dotnet run -c Release -- ages <out.json> <spec> [seeds=1-4] [steps=young,adult,old] [grey]
//   One sitter a row, older along it: the same seed with only the age changed.
// dotnet run -c Release -- beast <out.json> <species|all> [seeds=1-4] [size=80x80]
// dotnet run -c Release -- ground <out.json> <Backdrop.Kind> [seeds=1-8] [size=80x80]
//   A ground alone, with no sitter in front of it: what a landscape (or any ground) draws, captioned.
//
// Switches for comparing the flat sitter with and without what the second pass added:
//   PA_OFF=grain,glitch,frame,quirks,invert,strange,letters   turn those off (strange: the seeded uncanny touches;
//                      letters: the figure in block shades, not cut in characters)
//   PA_FRAME=<Frame>   force a frame (PointedArch, RoundArch, Trefoil, Tondo, Quatrefoil, Border, Legend, Lozenge,
//                      Oval, Initial, Torn, Thorns, Parapet, None)
//   PA_QUIRK=Teeth+UnevenEyes   force these small wrongnesses (Quirk enum) in place of the drawn ones
//   RENDER=sculpt   the earlier shaded generator
// Switches for the third pass, the variety between sitters:
//   PA_FACE=<Visage>   the face's cast (Oval, Long, Round, Square, Heart, Pear, Diamond, Narrow, Moon, Wedge)
//   PA_BUILD=<-1..1>   gaunt (-1) to fat (1)
//   PA_SHOT=<Shot>     how much of the picture the sitter fills (Distant, Half, Bust, Close, Extreme)
//   PA_BACK=<Backdrop.Kind>   force a ground (the ten earlier ones, and Landscape, Damask, Diaper, Glory,
//                      Thicket, Ossuary, Pyre, Millefleur)
//   PA_SPREAD=<float>  how far each sitter's proportions stray from the cast's (1 is the usual, 2 the extreme)
//   PA_YAW=<float>     turn the head (0 faces the viewer; the drawn range is about -0.6 to 0.6)
//   PA_PLATE=<name>    draw each sitter as the species screen's ethnographic plate, captioned <name>
//   PA_DARK, PA_VIG, PA_CEIL, PA_MUTE, PA_BURN   try another gloom (Look.Gloom: darkness, vignette, ceiling, muting,
//                                       the share let burn to white)
//   PA_LEGIBLE=pose,halo,eyes,expose|none   draw only these parts of what keeps a face legible (Legibility, all by
//                                       default): no near profile, no speck of a figure; the ground parted from the
//                                       figure; eyes and teeth lit past the gloom; exposed for the face

ReadSwitches();
string mode = args.Length > 0 ? args[0] : "human";
string outPath = args.Length > 1 ? args[1] : "portraits.json";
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

int[] Seeds(string s)
{
    var list = new List<int>();
    foreach (var part in s.Split(','))
        if (part.Contains('-')) { var ab = part.Split('-').Select(int.Parse).ToArray(); for (int i = ab[0]; i <= ab[1]; i++) list.Add(i); }
        else list.Add(int.Parse(part));
    return list.ToArray();
}

(int w, int h) Size(string s) { var p = s.Split('x').Select(int.Parse).ToArray(); return (p[0], p[1]); }

HumanArgs Spec(string spec, int seed)
{
    var d = spec.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(kv => kv.Split('=')).Where(kv => kv.Length == 2)
        .ToDictionary(kv => kv[0].Trim().ToLower(), kv => kv[1].Trim());
    var r = new Rng((ulong)seed * 7919 + 13);
    T Get<T>(string key) where T : struct, Enum
    {
        var all = Enum.GetValues<T>();
        T pick = all[r.I(0, all.Length)];
        if (d.TryGetValue(key, out var v) && v != "*") return Enum.Parse<T>(v, true);
        return pick;
    }
    var a = new HumanArgs(Get<Sex>("sex"), Get<AgeBand>("age"), Get<SkinColor>("skin"), Get<EyeColor>("eyes"), Get<HairColor>("hair"), Get<HairShape>("shape"), Get<EyeShape>("eyeshape"));
    return a;
}

string Describe(HumanArgs a) => $"{a.Sex} {a.Age.ToString().ToLower()} {a.Skin.ToString().ToLower()} · eyes {a.Eyes.ToString().ToLower()} {a.EyeShape.ToString().ToLower()} · hair {a.Hair.ToString().ToLower()} {a.HairShape.ToString().ToLower()}";

switch (mode)
{
    case "human":
    {
        string spec = args.Length > 2 ? args[2] : "";
        var seeds = Seeds(args.Length > 3 ? args[3] : "1-8");
        var (w, h) = Size(args.Length > 4 ? args[4] : "80x80");
        foreach (int seed in seeds)
        {
            var a = Spec(spec, seed);
            var sw = Stopwatch.StartNew();
            var plate = Environment.GetEnvironmentVariable("PA_PLATE") is { Length: > 0 } pc ? new Plate { Number = seed, Caption = pc } : null;
            var art = (Overrides.Sculpt ? Humans.Draw(a, (uint)seed, w, h, out string notes) : Sitters.Draw(a, (uint)seed, w, h, out notes, plate));
            double ms = sw.Elapsed.TotalMilliseconds;
            Console.WriteLine($"s{seed,-4} {ms,5:F0} ms  {Describe(a)} · {notes}");
            Add($"s{seed} {Describe(a)}", notes, art, ms);
        }
        break;
    }
    case "ages":
    {
        string spec = args.Length > 2 ? args[2] : "";
        var seeds = Seeds(args.Length > 3 ? args[3] : "1-4");
        var steps = (args.Length > 4 ? args[4] : "young,adult,old").Split(',');
        bool grey = args.Contains("grey");
        var (w, h) = (80, 80);
        foreach (int seed in seeds)
        {
            var baseArgs = Spec(spec, seed);
            foreach (var step in steps)
            {
                var a = float.TryParse(step, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v)
                    ? baseArgs with { Age = v < 0.3f ? AgeBand.Young : v < 0.7f ? AgeBand.Adult : AgeBand.Old, Age01 = v, Greying = grey }
                    : baseArgs with { Age = Enum.Parse<AgeBand>(step, true), Greying = grey };
                var sw = Stopwatch.StartNew();
                var art = (Overrides.Sculpt ? Humans.Draw(a, (uint)seed, w, h, out string notes) : Sitters.Draw(a, (uint)seed, w, h, out notes));
                double ms = sw.Elapsed.TotalMilliseconds;
                Console.WriteLine($"s{seed,-4} {step,-6} {ms,5:F0} ms  {notes}");
                Add($"s{seed} {step} {Describe(a)}", notes, art, ms);
            }
        }
        break;
    }
    case "ground":
    {
        // A ground alone, no sitter: dotnet run -c Release -- ground <out.json> <Backdrop.Kind> [seeds] [size]
        var kind = Enum.Parse<Backdrop.Kind>(args.Length > 2 ? args[2] : "Landscape", true);
        var seeds = Seeds(args.Length > 3 ? args[3] : "1-8");
        var (w, h) = Size(args.Length > 4 ? args[4] : "80x80");
        foreach (int seed in seeds)
        {
            var sw = Stopwatch.StartNew();
            var c = new Canvas(w, h, (uint)seed);
            float k = w / 80f, hx = w / 2f, hy = h * 0.43f, hr = 26 * k;
            var hue = (Hue)(seed % 3);
            string notes = kind == Backdrop.Kind.Landscape
                ? Country.Paint(c, c.Sub("backdrop"), hx, hy, hr, hue)
                : kind.ToString().ToLowerInvariant();
            if (kind != Backdrop.Kind.Landscape) Backdrop.Paint(c, kind, c.Sub("backdrop"), hx, hy, hr, hue);
            var art = Converter.Convert(c, Look.Grit(c.Sub("grit")), "");
            double ms = sw.Elapsed.TotalMilliseconds;
            Console.WriteLine($"{kind,-11} s{seed,-4} {ms,5:F0} ms  {notes}");
            Add($"{kind} s{seed}", notes, art, ms);
        }
        break;
    }
    case "beast":
    {
        string which = args.Length > 2 ? args[2] : "all";
        var seeds = Seeds(args.Length > 3 ? args[3] : "1-4");
        var (w, h) = Size(args.Length > 4 ? args[4] : "80x80");
        var kinds = which == "all" ? Enum.GetValues<Kind>() : which.Split(',').Select(k => Enum.Parse<Kind>(k, true)).ToArray();
        foreach (var kind in kinds)
            foreach (int seed in seeds)
            {
                var sw = Stopwatch.StartNew();
                var art = Beasts.Draw(kind, (uint)seed, w, h, out string notes);
                double ms = sw.Elapsed.TotalMilliseconds;
                Console.WriteLine($"{kind,-13} s{seed,-4} {ms,5:F0} ms  {notes}");
                Add($"{kind} s{seed}", notes, art, ms);
            }
        break;
    }
}

json.Append(']');
File.WriteAllText(outPath, json.ToString());
Console.WriteLine($"{count} portraits, {total / Math.Max(1, count):F0} ms each, slowest {worst:F0} ms; wrote {outPath}");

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


// The switches above, read once into the kit's Overrides (the game leaves them all unset).
static void ReadSwitches()
{
    static string Env(string n) => Environment.GetEnvironmentVariable(n) is { Length: > 0 } v ? v : null;
    static float F(string v) => float.Parse(v, System.Globalization.CultureInfo.InvariantCulture);
    if (Env("PA_FACE") is { } face) Overrides.Face = Enum.Parse<Visage>(face, true);
    if (Env("PA_BUILD") is { } build) Overrides.Build = F(build);
    if (Env("PA_SHOT") is { } shot) Overrides.Shot = Enum.Parse<Shot>(shot, true);
    if (Env("PA_BACK") is { } back) Overrides.Back = Enum.Parse<Backdrop.Kind>(back, true);
    if (Env("PA_SPREAD") is { } spread) Overrides.Spread = F(spread);
    if (Env("PA_YAW") is { } yaw) Overrides.Yaw = F(yaw);
    if (Env("PA_OFF") is { } off)
        foreach (var part in off.Split(',', StringSplitOptions.RemoveEmptyEntries)) Overrides.Off |= Enum.Parse<Layer>(part, true);
    if (Env("PA_QUIRK") is { } quirks) Overrides.Quirks = quirks.Split('+').Select(q => Enum.Parse<Quirk>(q, true)).ToList();
    if (Env("PA_FRAME") is { } frame) Overrides.Frame = Enum.Parse<Frame>(frame, true);
    Overrides.Sculpt = Env("RENDER") == "sculpt";
    if (Env("STYLE") is { } style) Overrides.Style = Enum.Parse<SculptStyle>(style, true);
    if (Env("SKIN") is { } skin) Overrides.SkinRamp = skin[0];
    if (Env("SHARP") is { } sharp) Overrides.Sharpen = F(sharp);
    if (Env("PA_DARK") is { } dark) Overrides.Darkness = F(dark);
    if (Env("PA_VIG") is { } vig) Overrides.Vignette = F(vig);
    if (Env("PA_CEIL") is { } ceil) Overrides.Ceiling = F(ceil);
    if (Env("PA_MUTE") is { } mute) Overrides.Muted = F(mute);
    if (Env("PA_BURN") is { } burn) Overrides.Burn = F(burn);
    if (Env("PA_LEGIBLE") is { } leg)
    {
        Overrides.Legible = Legibility.None;
        foreach (var part in leg.Split(',', StringSplitOptions.RemoveEmptyEntries)) Overrides.Legible |= Enum.Parse<Legibility>(part, true);
    }
}
