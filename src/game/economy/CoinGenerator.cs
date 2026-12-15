using System;
using System.Collections.Generic;
using System.Linq;
using OpenTK.Mathematics;
using Cathedral.Game.History.Generation;

namespace Cathedral.Game.Economy;

/// <summary>
/// Makes one coin: a name and an icon, for a stuff, at a place in its system.
///
/// <para><b>Names are of four kinds</b>, because coins are named in four ways and a world's systems
/// should not all sound alike:</para>
/// <list type="bullet">
/// <item>a word of the world's own tongue (<c>tolk</c>, <c>vashene</c>);</item>
/// <item>the stuff and the shape, plainly (<c>salt cake</c>, <c>iron nail</c>, <c>copper ring</c>), as
/// a market would call a thing it weighs;</item>
/// <item>what is stamped on it (<c>crown</c>, <c>tower</c>, <c>sheaf</c>), as a scute is a shield;</item>
/// <item>whoever struck it (<c>dorvane</c> from Dorvan), as the aquila is Aqilon's coin.</item>
/// </list>
///
/// <para><b>The icon is one of a few glyphs the stuff can take</b> — a bar or a cake for salt, a ring or
/// a holed coin for iron, a round coin for the metals — in the stuff's colour. Every glyph here is
/// one the game's fonts draw (<c>tools/glyph_audit.py</c>). Two coins of one world never share both
/// glyph and colour (<see cref="WorldIcons"/>), or the purse could not tell them apart.</para>
/// </summary>
public static class CoinGenerator
{
    /// <summary>The shapes a coin of a stuff may be: (form word, glyph).</summary>
    private static readonly Dictionary<CoinMaterial, (string Form, char Glyph)[]> Shapes = new()
    {
        [CoinMaterial.Clay]     = new[] { ("token", '◍'), ("tally", '▪'), ("seal", '◌') },
        [CoinMaterial.Bone]     = new[] { ("tally", '▯'), ("disc", '○'), ("chip", '◇') },
        [CoinMaterial.Lead]     = new[] { ("bit", '▪'), ("token", '◘'), ("slug", '●') },
        [CoinMaterial.Iron]     = new[] { ("nail", '▮'), ("ring", '○'), ("bit", '◘'), ("key", '⊶') },
        [CoinMaterial.Tin]      = new[] { ("mite", '◌'), ("disc", '◎'), ("scale", '◒') },
        [CoinMaterial.Copper]   = new[] { ("bit", '⊙'), ("ring", '◎'), ("penny", '⊚'), ("square", '▣') },
        [CoinMaterial.Bronze]   = new[] { ("wheel", '⊕'), ("shield", '◈'), ("piece", '⊛'), ("square", '▣') },
        [CoinMaterial.Glass]    = new[] { ("bead", '◆'), ("drop", '◊'), ("eye", '◉') },
        [CoinMaterial.Salt]     = new[] { ("cake", '▬'), ("bar", '▮'), ("block", '■'), ("brick", '▭') },
        [CoinMaterial.Silver]   = new[] { ("mark", '◉'), ("moon", '◐'), ("star", '✧'), ("shield", '⬡') },
        [CoinMaterial.Electrum] = new[] { ("sun", '☼'), ("star", '✶'), ("disc", '⬢') },
        [CoinMaterial.Gold]     = new[] { ("crown", '✪'), ("sun", '☉'), ("star", '✦'), ("piece", '⬢'), ("wheel", '❂') },
    };

    /// <summary>What may be stamped on a coin, and so name it.</summary>
    private static readonly string[] Motifs =
    {
        "crown", "tower", "sheaf", "hound", "stag", "boar", "ship", "key", "hand", "eye", "moon", "sun",
        "wheel", "anvil", "oak", "owl", "serpent", "bell", "gate", "spear", "plough", "harp", "lamp", "fish",
    };

    /// <summary>Endings that make a name out of a ruler's ("Dorvan" → "dorvane").</summary>
    private static readonly string[] RulerSuffixes = { "e", "et", "al", "ine", "ar", "on", "a" };

    /// <summary>The glyphs a coin of <paramref name="m"/> may take.</summary>
    public static char[] GlyphsOf(CoinMaterial m) => Shapes[m].Select(s => s.Glyph).ToArray();

    public enum NameKind { Native, Plain, Motif, Ruler }

    /// <summary>
    /// A coin of <paramref name="material"/> worth <paramref name="value"/>, its name unique in
    /// <paramref name="taken"/> (which it joins), its icon fresh in <paramref name="icons"/>.
    /// <paramref name="ruler"/> is the name of whoever strikes it, for a coin named after them.
    /// </summary>
    public static Coin Make(Random rng, WorldLanguage names, string id, CoinMaterial material, int value,
                            ISet<string> taken, WorldIcons icons, string? ruler = null, NameKind? kind = null)
    {
        var shapes = Shapes[material];
        var (form, glyph) = shapes[rng.Next(shapes.Length)];

        string name = "";
        for (int attempt = 0; attempt < 12 && (name.Length == 0 || taken.Contains(name)); attempt++)
        {
            var k = kind ?? DrawKind(rng, ruler != null, value);
            name = k switch
            {
                NameKind.Native => NativeWord(names),
                NameKind.Motif  => Motifs[rng.Next(Motifs.Length)],
                NameKind.Ruler when ruler != null => RulerCoin(ruler, rng),
                _               => $"{material.Word()} {form}",
            };
            kind = null;   // a forced kind that collided falls back to drawing
            if (attempt > 6) name = $"{material.Word()} {form}" + (attempt > 8 ? $" {Motifs[rng.Next(Motifs.Length)]}" : "");
        }
        taken.Add(name);

        var color = material.Color();
        glyph = icons.Claim(glyph, color, material, shapes.Select(s => s.Glyph).ToArray());
        return new Coin(id, name, Coin.Pluralise(name), glyph, material, value, color);
    }

    private static NameKind DrawKind(Random rng, bool hasRuler, int value)
    {
        // A precious coin is the one a ruler puts their name to; small change is named by what it is.
        int native = 30, plain = value <= 4 ? 40 : 22, motif = 22, ruler = hasRuler ? (value >= 12 ? 26 : 6) : 0;
        int roll = rng.Next(native + plain + motif + ruler);
        if ((roll -= native) < 0) return NameKind.Native;
        if ((roll -= plain) < 0) return NameKind.Plain;
        if ((roll -= motif) < 0) return NameKind.Motif;
        return NameKind.Ruler;
    }

    private static string NativeWord(WorldLanguage names)
    {
        string w = names.Word().ToLowerInvariant();
        return w.Length > 8 ? w[..8] : w;
    }

    /// <summary>"Dorvan" → "dorvane": the first name of the one who struck it, with a coin's ending.</summary>
    public static string RulerCoin(string ruler, Random rng)
    {
        string first = ruler.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? ruler;
        string stem = new string(first.Where(char.IsLetter).ToArray()).ToLowerInvariant();
        if (stem.Length == 0) stem = "ruler";
        if (stem.Length > 7) stem = stem[..7];
        string suffix = RulerSuffixes[rng.Next(RulerSuffixes.Length)];
        // Do not double a vowel: "mira" + "a" is "mira", "mira" + "et" is "miret".
        if ("aeiouy".Contains(stem[^1]) && "aeiouy".Contains(suffix[0])) stem = stem[..^1].Length > 1 ? stem[..^1] : stem;
        return stem + suffix;
    }
}

/// <summary>
/// The icons already given on one world, so that no two coins of it look the same: a coin whose
/// first glyph is taken in its colour tries the stuff's other shapes, then any free glyph.
/// </summary>
public sealed class WorldIcons
{
    private readonly HashSet<(char, Vector4)> _used = new();

    /// <summary>Glyphs any stuff may fall back on once its own shapes are spent.</summary>
    private static readonly char[] Spare = { '◑', '◓', '◔', '◕', '⊜', '⊝', '⊗', '⊘', '⬣', '⬟', '⬠', '⏣', '⎔', '◭', '◬', '✷', '✸', '⁂', '¤' };

    public void Reserve(char glyph, Vector4 color) => _used.Add((glyph, color));

    public char Claim(char preferred, Vector4 color, CoinMaterial material, char[] alternatives)
    {
        if (_used.Add((preferred, color))) return preferred;
        foreach (var g in alternatives) if (_used.Add((g, color))) return g;
        foreach (var g in Spare) if (_used.Add((g, color))) return g;
        _used.Add((preferred, color));
        return preferred;
    }
}
