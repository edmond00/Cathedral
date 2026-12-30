using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Cathedral.Game.MindArt;
using Cathedral.Game.Narrative;

namespace Cathedral.Game.AreaArt;

/// <summary>
/// The picture of a mind: what a modus mentis looks like over the text it writes. Every mind has one,
/// and only one: it is a fixed asset, drawn from the mind's id (<see cref="Minds.Hash"/>) and never
/// from the run's seed, so a mind looks the same in every run on every machine, as the sky does.
///
/// <para>Sixteen minds are drawn by hand (<c>Bespoke.cs</c>); every other one is a sigil, a line of
/// <c>Table.cs</c> (one or two symbols, a ground, two hues and a frame), written by
/// <c>tools/mind_art/draft_table.py</c> from <c>tools/mind_art/sigils.tsv</c>. A mind with neither
/// is drawn from a sigil made up from its id, and <c>--mind-art-audit</c> fails it. See the
/// <c>mind-art</c> skill.</para>
///
/// <para>A mind that is a later version of another (<see cref="ModusMentis.Likeness"/>: the childhood
/// reminescence once the childhood is over) is drawn as that one: the same id, name and page, and so
/// the very same picture.</para>
///
/// <para>This file lives outside <c>src/game/art/mind/</c> because <c>tools/mind_art</c> compiles that
/// folder alone, without the game's types.</para>
/// </summary>
public static class MindPictures
{
    /// <summary>The room a mind's picture takes, in the terminal's cells: half the width of a scene's.</summary>
    public const int CellsW = 40;
    public const int CellsH = 30;

    /// <summary>Width and height in the picture's own cells: the room times <see cref="AreaPictures.Scale"/>, 80x60.</summary>
    public static int Width => CellsW * AreaPictures.Scale;
    public static int Height => CellsH * AreaPictures.Scale;

    // One drawing a mind and size, made once: a second ask waits for the first, two minds draw at once
    // (the kit keeps no state between drawings; the audit draws every mind in parallel, twice).
    private static readonly ConcurrentDictionary<(string Id, int W, int H), Lazy<Art?>> _cache = new();

    /// <summary>
    /// The picture of <paramref name="mind"/>, drawn once a run and kept: its
    /// <see cref="ModusMentis.Likeness"/>'s, which is itself for every mind but a later version of
    /// another. Null only when drawing it threw, which the audit would have said. Safe from any
    /// thread: the text it heads is often begun on the generation's own.
    /// </summary>
    public static Art? For(ModusMentis mind)
    {
        var face = mind.Likeness;
        // A mind of history is one per subject, with no line of the table: an iconography is an
        // embroidered strip with its subject's name (MindArt.IconographyArt), an opinion its event in a
        // setting of its stance with its own name on it (MindArt.HistoricalArt).
        if (face is Narrative.ModiMentis.HistoryModusMentis { Subject: not null } past)
            return _cache.GetOrAdd((past.ModusMentisId, Width, Height), key => new Lazy<Art?>(() => DrawRecipe(key.Id, () => past switch
            {
                Narrative.ModiMentis.HistoricalModusMentis held => MindArt.HistoricalArt.Recipe(held.ModusMentisId, held.DisplayName,
                    (MindArt.IconSubject)(int)held.Kind, (MindArt.OpinionStance)((int)held.Stance - 1), held.MenuDescription),
                _ => MindArt.IconographyArt.Recipe(past.ModusMentisId, past.DisplayName, (MindArt.IconSubject)(int)past.Kind, past.MenuDescription, past.Title),
            }, key.W, key.H))).Value;
        return For(face.ModusMentisId, face.DisplayName, Width, Height, face.MenuDescription);
    }

    /// <summary>The picture of the mind <paramref name="id"/> at a given size (the audit's and the tool's door).</summary>
    public static Art? For(string id, string name, int w, int h, string? text = null)
        => _cache.GetOrAdd((id, w, h), key => new Lazy<Art?>(() => Draw(key.Id, name, key.W, key.H, text))).Value;

    private static Art? Draw(string id, string name, int w, int h, string? text)
        => DrawRecipe(id, () => Minds.For(id, name, text), w, h);

    private static Art? DrawRecipe(string id, Func<MindRecipe> make, int w, int h)
    {
        try
        {
            var recipe = make();
            return Frames.Draw(recipe, recipe.Frame, w, h, out _);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[mind-art] {id} failed: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// The room a mind's vignette takes on the Memory tab, in the terminal's cells: the whole picture,
    /// in its own proportions (4:3), in the top-left corner of the detail box, its description round it.
    /// </summary>
    public const int VignetteCellsW = 16;
    public const int VignetteCellsH = 12;

    private static readonly ConcurrentDictionary<string, Lazy<Art?>> _vignettes = new();

    /// <summary>
    /// The vignette of <paramref name="mind"/>: its picture brought down to
    /// <see cref="VignetteCellsW"/> by <see cref="VignetteCellsH"/> cells of the half-cell layer,
    /// each half cell four braille dots, as an area's picture is brought down to a card of the
    /// narration's map (<see cref="AreaPictures.Reduce"/>). Always in half cells, whatever
    /// <see cref="AreaPictures.Scale"/> is: 32x24 of them, read off the 80x60 picture. Kept a run;
    /// null where <see cref="For(ModusMentis)"/> is.
    /// </summary>
    public static Art? Vignette(ModusMentis mind)
        => _vignettes.GetOrAdd(mind.Likeness.ModusMentisId, _ => new Lazy<Art?>(() =>
        {
            var full = For(mind);
            return full == null ? null : AreaPictures.Reduce(full, 2 * VignetteCellsW, 2 * VignetteCellsH, stretch: true);
        })).Value;

    /// <summary>
    /// Draws the pictures of <paramref name="minds"/> on a thread of their own, so the first text each
    /// writes does not wait for its drawing (some tens of milliseconds each) on the frame it opens.
    /// Called as a visit opens, for every member's minds.
    /// </summary>
    public static void Warm(IEnumerable<ModusMentis> minds)
    {
        var todo = minds.Where(m => !_cache.ContainsKey((m.Likeness.ModusMentisId, Width, Height))).ToList();
        if (todo.Count == 0) return;
        Task.Run(() => { foreach (var m in todo) For(m); });
    }
}
