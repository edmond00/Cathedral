using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using Cathedral.Game.Scene;

namespace Cathedral.Game.AreaArt;

/// <summary>
/// <c>--area-art-audit</c>: every kind of area has a picture, and every picture can be drawn.
///
/// <para>A kind with no generator shows a scene box with no art (and logs <c>[area-art]</c>), and a
/// generator that throws does the same: nothing else would notice either. So this fails (✗):</para>
/// <list type="bullet">
/// <item>a concrete <see cref="Area"/> subclass with no entry in <see cref="AreaPictures.Generators"/>;</item>
/// <item>a generator that throws, or draws the wrong size, at any of the four lights and a few seeds;</item>
/// <item>a picture with a cell of a fourth hue (the three are purple, yellow and grey), or one almost blank.</item>
/// </list>
/// <para>And notes the generator classes nothing registers, and the slowest draws.</para>
/// </summary>
public static class AreaArtAudit
{
    static readonly uint[] Seeds = { 1, 42, 1234567 };

    public static string BuildReport()
    {
        var sb = new StringBuilder();
        int failures = 0;
        void Fail(string s) { sb.AppendLine("  ✗ " + s); failures++; }

        sb.AppendLine("=== AREA ART AUDIT ===");

        // Every concrete area kind has a generator.
        var kinds = typeof(Area).Assembly.GetTypes()
            .Where(t => typeof(Area).IsAssignableFrom(t) && !t.IsAbstract)
            .OrderBy(t => t.Name).ToList();
        var missing = kinds.Where(k => !AreaPictures.Generators.ContainsKey(k)).ToList();
        sb.AppendLine($"area kinds: {kinds.Count}, with a generator: {kinds.Count - missing.Count}");
        foreach (var k in missing) Fail($"no generator for {k.Name} (add it to AreaPictures.Generators)");

        // Every generator class the game holds, registered or not.
        var registered = AreaPictures.Generators.Values.Select(g => g.GetType())
            .Append(AreaPictures.Sleeper.GetType()).ToHashSet();
        var unused = typeof(AreaArtGenerator).Assembly.GetTypes()
            .Where(t => typeof(AreaArtGenerator).IsAssignableFrom(t) && !t.IsAbstract && !registered.Contains(t))
            .Select(t => t.Name).OrderBy(n => n).ToList();
        if (unused.Count > 0)
            sb.AppendLine($"  note: {unused.Count} generator(s) nothing registers: {string.Join(", ", unused)}");

        // Draw each distinct generator at every light.
        var generators = AreaPictures.Generators.Values.Append(AreaPictures.Sleeper)
            .GroupBy(g => g.GetType()).Select(g => g.First()).OrderBy(g => g.Name).ToList();
        // In parallel: a generator holds no state between draws (its canvas and generator are its own).
        var results = new (string name, double ms, List<string> faults, int drawn)[generators.Count];
        System.Threading.Tasks.Parallel.For(0, generators.Count, gi =>
        {
            var gen = generators[gi];
            var faults = new List<string>();
            double worst = 0;
            int n = 0;
            foreach (Tod tod in Enum.GetValues<Tod>())
            foreach (var seed in Seeds)
            {
                var sw = Stopwatch.StartNew();
                Art art;
                try { art = gen.Generate(seed, AreaPictures.Width, AreaPictures.Height, tod); }
                catch (Exception e)
                {
                    faults.Add($"{gen.Name} seed {seed} {tod}: threw {e.GetType().Name}: {e.Message}");
                    continue;
                }
                worst = Math.Max(worst, sw.Elapsed.TotalMilliseconds);
                n++;

                if (art.W != AreaPictures.Width || art.H != AreaPictures.Height || art.G.Length != art.W * art.H)
                {
                    faults.Add($"{gen.Name} seed {seed} {tod}: drew {art.W}x{art.H}, not {AreaPictures.Width}x{AreaPictures.Height}");
                    continue;
                }
                int ink = art.G.Count(ch => ch != ' ' && ch != '\0');
                if (ink < art.G.Length / 10)
                    faults.Add($"{gen.Name} seed {seed} {tod}: almost blank ({ink} of {art.G.Length} cells drawn)");
                for (int i = 0; i < art.G.Length; i++)
                {
                    string? stray = StrayHue(art.Fg[i]) ?? (art.Bg != null ? StrayHue(art.Bg[i]) : null);
                    if (stray == null) continue;
                    faults.Add($"{gen.Name} seed {seed} {tod}: cell {i % art.W},{i / art.W} '{art.G[i]}' is {stray}");
                    break;
                }
            }
            results[gi] = (gen.Name, worst, faults, n);
        });
        foreach (var r in results) foreach (var f in r.faults) Fail(f);
        int drawn = results.Sum(r => r.drawn);
        var times = results.Select(r => (r.name, r.ms)).ToList();
        sb.AppendLine($"generators: {generators.Count}, pictures drawn: {drawn}");
        sb.AppendLine("slowest (worst of " + Seeds.Length * 4 + " draws each):");
        foreach (var (name, ms) in times.OrderByDescending(t => t.ms).Take(5))
            sb.AppendLine($"  {name,-24} {ms,7:0.0} ms");

        if (failures > 0) sb.AppendLine($"--- {failures} FAILURE(S) ---");
        else sb.AppendLine("OK");
        return sb.ToString();
    }

    /// <summary>
    /// Null when an 0xRRGGBB colour is grey, yellowish or purplish (the root CLAUDE.md's three
    /// shapes); otherwise what it is. Near-black and near-grey colours read as grey whatever their cast.
    /// </summary>
    internal static string? StrayHue(uint rgb)
    {
        int r = (int)(rgb >> 16) & 255, g = (int)(rgb >> 8) & 255, b = (int)rgb & 255;
        int max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
        if (max < 24 || max - min <= 14) return null;           // black, or grey
        if (r >= b && g + 6 >= b && g <= r + 8) return null;     // yellow / ochre: r and g over b, never greener than red
        if (r >= g + (max - min) / 4 && b + 6 >= g) return null; // purple: red and blue over green (blue alone is not)
        return $"#{rgb:X6} (not purple, yellow or grey)";
    }
}
