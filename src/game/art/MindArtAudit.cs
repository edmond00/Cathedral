using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using Cathedral.Game.MindArt;
using Cathedral.Game.Narrative;
using Cathedral.Game.Narrative.Preview;

namespace Cathedral.Game.AreaArt;

/// <summary>
/// <c>--mind-art-audit</c>: every modus mentis has a picture of its own, and every picture can be
/// drawn.
///
/// <para>A mind with no line in the table is still drawn, from a sigil made up from its id
/// (<see cref="Minds.Fallback"/>), and a picture that throws shows the text box with no picture and
/// logs <c>[mind-art]</c>: nothing else would notice either. So this fails (✗):</para>
/// <list type="bullet">
/// <item>a modus mentis with neither a drawing (<c>Bespoke.cs</c>, or a work of its medium in
/// <c>Works.cs</c>) nor a sigil (<c>Table.cs</c>);</item>
/// <item>a drawing or a sigil for an id no modus mentis has (a mind renamed or removed);</item>
/// <item>a sigil naming a symbol nothing draws, two sigils of the same two symbols, or two minds
/// drawn the same;</item>
/// <item>a picture that throws, is the wrong size, is almost blank, has a cell of a fourth hue, or
/// comes out differently drawn twice (one mind, one picture, in every run);</item>
/// <item>a mind whose title is wider than the box its picture makes;</item>
/// <item>a later version of a mind (<see cref="ModusMentis.Likeness"/>) whose likeness is not a
/// registered mind of the same name, or that has a drawing or a sigil of its own, which would never be
/// drawn.</item>
/// </list>
/// <para>It also draws an iconography of every kind of subject, and an opinion of every kind in both
/// settings of every stance, with a short name and a long one, and fails one that throws, is almost blank, has a cell of a fourth hue or differs drawn
/// twice, or whose vignette has a fourth hue or is a nearly white sheet: those minds are made at run time and are in no registry.</para>
/// <para>And notes the symbols no mind uses, how many minds each frame holds, and the slowest draws.</para>
/// </summary>
public static class MindArtAudit
{
    public static string BuildReport()
    {
        var sb = new StringBuilder();
        int failures = 0;
        void Fail(string s) { sb.AppendLine("  ✗ " + s); failures++; }

        sb.AppendLine("=== MIND ART AUDIT ===");

        // The registry's templates, and the minds built from a run's own state, which it never holds:
        // the childhood's memory carried into play. A tool's synthetic mind (`item:<id>`) is drawn from
        // a sigil made up from its id, as any mind with no line would be, and is not audited.
        var every = ModusMentisRegistry.Instance.GetAllModiMentis()
            .Append(new Cathedral.Game.Narrative.ModiMentis.ChildhoodMemoryModusMentis(""))
            .OrderBy(m => m.ModusMentisId).ToList();
        var bespoke = Minds.All.Select(m => m.Id).ToHashSet();
        var works = Minds.Works.Select(m => m.Id).ToHashSet();
        bespoke.UnionWith(works);

        // A later version of a mind wears that mind's picture (ModusMentis.Likeness): the childhood
        // reminescence once the childhood is over. It is drawn as its likeness, so its likeness must be
        // a mind of the registry (drawn below) and of the same name, and it has no picture of its own.
        var versions = every.Where(m => !ReferenceEquals(m.Likeness, m)).ToList();
        foreach (var v in versions)
        {
            var face = v.Likeness;
            if (!ReferenceEquals(ModusMentisRegistry.Instance.GetModusMentis(face.ModusMentisId), face))
                Fail($"{v.ModusMentisId}: wears the likeness of {face.ModusMentisId}, which is not the registry's mind");
            if (!ReferenceEquals(face.Likeness, face))
                Fail($"{v.ModusMentisId}: wears the likeness of {face.ModusMentisId}, itself a version of {face.Likeness.ModusMentisId}");
            if (face.DisplayName != v.DisplayName)
                Fail($"{v.ModusMentisId}: named \"{v.DisplayName}\", and wears the likeness of {face.ModusMentisId}, named \"{face.DisplayName}\"");
            if (bespoke.Contains(v.ModusMentisId) || MindTable.All.ContainsKey(v.ModusMentisId))
                Fail($"{v.ModusMentisId}: wears the likeness of {face.ModusMentisId}, and has a drawing or a sigil of its own that is never drawn (take its line out of tools/mind_art/sigils.tsv)");
        }
        if (versions.Count > 0)
            sb.AppendLine($"versions of another mind, drawn as it: {string.Join(", ", versions.Select(v => $"{v.ModusMentisId} as {v.Likeness.ModusMentisId}"))}");

        var minds = every.Except(versions).ToList();
        var ids = minds.Select(m => m.ModusMentisId).ToHashSet();

        // Every mind has a picture of its own; every picture is of a mind.
        int known = 0;
        foreach (var m in minds)
        {
            if (Minds.Known(m.ModusMentisId)) known++;
            else Fail($"{m.ModusMentisId}: no drawing and no sigil (add a line to tools/mind_art/sigils.tsv, then run draft_table.py)");
        }
        sb.AppendLine($"modi mentis: {minds.Count}, drawn by hand: {bespoke.Count(id => ids.Contains(id) && !works.Contains(id))}, as a work of their medium: {works.Count(ids.Contains)}, by sigil: {MindTable.All.Keys.Count(ids.Contains)}, with neither: {minds.Count - known}");
        foreach (var id in bespoke.Where(id => !ids.Contains(id)).OrderBy(i => i))
            Fail($"{id}: drawn by hand or as a work (Bespoke.cs, Works.cs), but no modus mentis has that id");
        foreach (var id in Minds.All.Select(m => m.Id).Where(works.Contains).OrderBy(i => i))
            Fail($"{id}: both drawn by hand (Bespoke.cs) and as a work (Works.cs)");
        foreach (var id in MindTable.All.Keys.Where(id => !ids.Contains(id)).OrderBy(i => i))
            Fail($"{id}: a sigil in Table.cs, but no modus mentis has that id");
        foreach (var id in MindTable.All.Keys.Where(bespoke.Contains).OrderBy(i => i))
            Fail($"{id}: both drawn by hand (or as a work) and given a sigil; the sigil is never used");

        // The sigils: every symbol drawn, two crossed only if both are long things, no two minds of the
        // same symbol (or the same crossed pair, either way round) in the same frame.
        var drawn = Symbols.Drawn.ToHashSet();
        var used = new HashSet<Sym>();
        var pairs = new Dictionary<(Sym, Sym, Frame), string>();
        var bare = new Dictionary<(Ground, Frame), string>();
        foreach (var (id, s) in MindTable.All.OrderBy(kv => kv.Key))
        {
            // A bare sigil: no symbol, a subject ground the whole picture, in a frame that holds a field as
            // a picture; and a subject ground is never laid behind a symbol, where it would fight it.
            if (s.Symbol == Sym.None)
            {
                if (!Grounds.IsSubject(s.Ground)) Fail($"{id}: a bare sigil over {s.Ground}, a pattern and not a picture (Grounds.IsSubject)");
                if (!Frames.HoldsBare(s.Frame)) Fail($"{id}: a bare sigil in the {s.Frame} frame, which draws round a thing (Frames.HoldsBare)");
                if (s.Cross != Sym.None || s.Facing != Sym.None) Fail($"{id}: a bare sigil crosses or faces nothing");
                if (s.Look >= Frames.Looks(s.Frame)) Fail($"{id}: look {s.Look} of the {s.Frame} frame, which has {Frames.Looks(s.Frame)}");
                if (bare.TryGetValue((s.Ground, s.Frame), out var twin)) Fail($"{id} and {twin}: the same bare ground in the same frame ({s.Ground}, {s.Frame})");
                else bare[(s.Ground, s.Frame)] = id;
                continue;
            }
            if (Grounds.IsSubject(s.Ground)) Fail($"{id}: {s.Ground} is a picture of its own, for a bare sigil only, not a ground behind {s.Symbol}");
            used.Add(s.Symbol);
            if (!drawn.Contains(s.Symbol)) Fail($"{id}: its sigil names {s.Symbol}, which no symbol draws (Symbols.*.cs)");
            if (s.Cross != Sym.None)
            {
                used.Add(s.Cross);
                if (!drawn.Contains(s.Cross)) Fail($"{id}: its sigil crosses {s.Cross}, which no symbol draws (Symbols.*.cs)");
                else if (!Sigil.Crossable(s.Symbol, s.Cross)) Fail($"{id}: {s.Symbol} crossed with {s.Cross}; only two long things are crossed");
            }
            // What faces it on the other page of an open book (Folio's two-picture pages): drawn, and another
            // thing. Counted as used only where the mind's own page shows it (look 2, or the staggered trial).
            if (s.Facing != Sym.None && !drawn.Contains(s.Facing)) Fail($"{id}: its sigil is faced by {s.Facing}, which no symbol draws (Symbols.*.cs)");
            if (s.Facing != Sym.None && s.Frame == Frame.Folio && (FolioLayout)Math.Max(s.Look, 0) is FolioLayout.Diptych or FolioLayout.Staggered) used.Add(s.Facing);
            if (s.Facing != Sym.None && (s.Facing == s.Symbol || s.Facing == s.Cross)) Fail($"{id}: faced by {s.Facing}, the thing it already is");
            if (s.Look >= Frames.Looks(s.Frame)) Fail($"{id}: look {s.Look} of the {s.Frame} frame, which has {Frames.Looks(s.Frame)}");
            var key = s.Cross != Sym.None && s.Cross < s.Symbol ? (s.Cross, s.Symbol, s.Frame) : (s.Symbol, s.Cross, s.Frame);
            if (pairs.TryGetValue(key, out var other)) Fail($"{id} and {other}: the same symbol in the same frame ({s.Symbol}{(s.Cross != Sym.None ? $" crossed with {s.Cross}" : "")}, {s.Frame})");
            else pairs[key] = id;
        }
        if (bare.Count > 0) sb.AppendLine($"  bare sigils, the ground alone: {string.Join(", ", bare.OrderBy(kv => kv.Value).Select(kv => $"{kv.Value} ({kv.Key.Item1}, {kv.Key.Item2})"))}");
        var unused = drawn.Where(s => !used.Contains(s)).OrderBy(s => s.ToString()).ToList();
        if (unused.Count > 0)
            sb.AppendLine($"  note: {unused.Count} symbol(s) no sigil uses: {string.Join(", ", unused)}");

        // The title on the box's top edge must fit it: the name, a mark a level up to ten, a blank each side.
        int boxW = MindPictures.CellsW + 4;
        foreach (var m in minds)
        {
            int title = m.DisplayName.Length + 1 + 10 + 2;
            if (title > boxW - 2) Fail($"{m.ModusMentisId}: its title at level 10 is {title} cells, wider than the box's {boxW - 2}");
        }

        // Draw every mind twice, at the size the game draws it: in parallel, which is also how a race
        // on some state of the kit would show, as two drawings of one mind that differ.
        int w = MindPictures.Width, h = MindPictures.Height;
        Minds.For(minds[0].ModusMentisId, minds[0].DisplayName, minds[0].MenuDescription);   // builds the recipes once, before the threads
        var results = new (string id, Frame frame, double ms, string? fault, string? glyphs)[minds.Count];
        System.Threading.Tasks.Parallel.For(0, minds.Count, i =>
        {
            var m = minds[i];
            var recipe = Minds.For(m.ModusMentisId, m.DisplayName, m.MenuDescription);
            Art a, b;
            var sw = Stopwatch.StartNew();
            try
            {
                a = Frames.Draw(recipe, recipe.Frame, w, h, out _);
                sw.Stop();
                b = Frames.Draw(recipe, recipe.Frame, w, h, out _);
            }
            catch (Exception e)
            {
                results[i] = (m.ModusMentisId, recipe.Frame, 0, $"threw {e.GetType().Name}: {e.Message}", null);
                return;
            }
            string? fault = null;
            string glyphs = new string(a.G);
            if (a.W != w || a.H != h || a.G.Length != w * h) fault = $"drew {a.W}x{a.H}, not {w}x{h}";
            else if (glyphs != new string(b.G) || !a.Fg.SequenceEqual(b.Fg)) fault = "drawn twice, it differs: something in the kit is not seeded from the mind's id";
            else
            {
                int ink = a.G.Count(ch => ch != ' ' && ch != '\0');
                if (ink < a.G.Length / 10) fault = $"almost blank ({ink} of {a.G.Length} cells drawn)";
                for (int k = 0; k < a.G.Length && fault == null; k++)
                    if ((AreaArtAudit.StrayHue(a.Fg[k]) ?? (a.Bg != null ? AreaArtAudit.StrayHue(a.Bg[k]) : null)) is { } stray)
                        fault = $"cell {k % a.W},{k / a.W} '{a.G[k]}' is {stray}";
            }
            results[i] = (m.ModusMentisId, recipe.Frame, sw.Elapsed.TotalMilliseconds, fault, glyphs);
        });
        foreach (var r in results.Where(r => r.fault != null)) Fail($"{r.id}: {r.fault}");
        foreach (var same in results.Where(r => r.glyphs != null).GroupBy(r => r.glyphs).Where(g => g.Count() > 1))
            Fail($"{string.Join(" and ", same.Select(r => r.id))}: drawn the same");

        sb.AppendLine($"pictures drawn: {results.Count(r => r.fault == null)} at {w}x{h}, twice each");

        // The minds of history: one per subject, made at run time and so in no registry. An iconography of
        // every kind of subject, and an opinion of every kind in each of the two settings of every stance,
        // each once with a short name and once with one long enough to be broken over two lines and cut:
        // they all write a name on themselves.
        var icons = new List<(string what, Func<MindRecipe> make)>();
        foreach (var kind in Enum.GetValues<IconSubject>())
            for (int i = 0; i < 2; i++)
            {
                string title = i == 0 ? $"the {kind} of Vell" : $"the {kind} of Aldric Warrenby and Ethelwyn Marrowgate, Lords of the Seven Marches of the North";
                string length = i == 0 ? "short" : "long";
                int n = i;
                icons.Add(($"iconography of a {kind} ({length} name)",
                    () => IconographyArt.Recipe($"iconography:audit.{kind}#{n}", $"Iconography of {title}", kind, "", title)));
                foreach (var stance in Enum.GetValues<OpinionStance>())
                    for (int setting = 0; setting < 2; setting++)
                    {
                        int at = setting;
                        icons.Add(($"opinion of a {kind} ({stance}, setting {at}, {length} name)",
                            () => HistoricalArt.Recipe($"historical:audit.{kind}#{n}:{stance}", $"Threnody of {title}", kind, stance, "", at)));
                    }
            }
        var iconFaults = new string?[icons.Count];
        System.Threading.Tasks.Parallel.For(0, icons.Count, i =>
        {
            try
            {
                var recipe = icons[i].make();
                var a = Frames.Draw(recipe, recipe.Frame, w, h, out _);
                var b = Frames.Draw(recipe, recipe.Frame, w, h, out _);
                if (a.W != w || a.H != h) iconFaults[i] = $"drew {a.W}x{a.H}, not {w}x{h}";
                else if (new string(a.G) != new string(b.G) || !a.Fg.SequenceEqual(b.Fg)) iconFaults[i] = "drawn twice, it differs";
                else if (a.G.Count(ch => ch != ' ' && ch != '\0') < a.G.Length / 10) iconFaults[i] = "almost blank";
                else
                    for (int k = 0; k < a.G.Length && iconFaults[i] == null; k++)
                        if ((AreaArtAudit.StrayHue(a.Fg[k]) ?? (a.Bg != null ? AreaArtAudit.StrayHue(a.Bg[k]) : null)) is { } stray)
                            iconFaults[i] = $"cell {k % a.W},{k / a.W} '{a.G[k]}' is {stray}";
                iconFaults[i] ??= VignetteFault(a);
            }
            catch (Exception e) { iconFaults[i] = $"threw {e.GetType().Name}: {e.Message}"; }
        });
        for (int i = 0; i < icons.Count; i++)
            if (iconFaults[i] != null) Fail($"{icons[i].what}: {iconFaults[i]}");
        sb.AppendLine($"minds of history drawn: {iconFaults.Count(f => f == null)} of {icons.Count} (an iconography of every kind of subject, an opinion of every kind in both settings of every stance, a short name and a long one), twice each");
        sb.AppendLine("frames: " + string.Join(", ", results.GroupBy(r => r.frame).OrderByDescending(g => g.Count())
            .Select(g => $"{g.Key} {g.Count()}")));
        sb.AppendLine($"mean {results.Average(r => r.ms):0.0} ms; slowest:");
        foreach (var r in results.OrderByDescending(r => r.ms).Take(5))
            sb.AppendLine($"  {r.id,-28} {r.frame,-8} {r.ms,7:0.0} ms");

        if (failures > 0) sb.AppendLine($"--- {failures} FAILURE(S) ---");
        else sb.AppendLine("OK");
        return sb.ToString();
    }

    /// <summary>
    /// What is wrong with the small copy of <paramref name="full"/> the Memory tab shows, or null: a
    /// fourth hue, which its own colours are worked out near enough to make, or a pale ground left pale
    /// (<see cref="AreaPictures.Reduce"/> sets it down), which the screen shows as a white sheet.
    /// </summary>
    private static string? VignetteFault(Art full)
    {
        var a = AreaPictures.Reduce(full, 2 * MindPictures.VignetteCellsW, 2 * MindPictures.VignetteCellsH, stretch: true);
        int pale = 0;
        for (int k = 0; k < a.G.Length; k++)
        {
            if ((AreaArtAudit.StrayHue(a.Fg[k]) ?? AreaArtAudit.StrayHue(a.Bg[k])) is { } stray)
                return $"its vignette's cell {k % a.W},{k / a.W} is {stray}";
            uint c = a.Bg[k];
            if (Math.Min(c >> 16 & 255, Math.Min(c >> 8 & 255, c & 255)) > PaleCell) pale++;
        }
        return pale > a.G.Length * PaleCells
            ? $"its vignette is washed out: {pale} of {a.G.Length} cells are nearly white" : null;
    }

    /// <summary>The light (0-255) over which the dither shows a cell of cloth as white, and the share of a
    /// vignette's cells that may be.</summary>
    private const int PaleCell = 175;
    private const float PaleCells = 0.25f;
}
