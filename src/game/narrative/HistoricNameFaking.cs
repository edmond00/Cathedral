using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Cathedral.Game.History;
using Cathedral.Game.History.Generation;
using Cathedral.Game.History.Lore;

namespace Cathedral.Game.Narrative;

/// <summary>
/// The names of the world's history, hidden from the language model behind plain ones, as
/// <see cref="NameFakingRegistry"/> hides the names of the people of a scene: a small model that is
/// given "Aebbaeg" writes "Aebbeag". The model reads and writes "Matilda" and "Elmford"; the player
/// reads "Aebbaeg" and "Zhoa".
///
/// <para><b>One word, one stand-in.</b> Only the coined word is replaced, never what stands round it:
/// "the Principality of Zhoa" is given to the model as "the Principality of Elmford", so it knows a realm
/// when it reads one. A word is coined when the world's language made it (<see cref="WorldLanguage.Coined"/>),
/// or when it is a word of the name of something of the empire that is no English word
/// (<see cref="PlainWords"/>). A person's name takes a person's stand-in of their sex, anything
/// else a place's.</para>
///
/// <para><b>For the run, not for the scene.</b> A stand-in is drawn the first time a text needs it and
/// kept while the world lasts, because the persona of a mind of history names its event and stays in
/// the model's slot from one visit to the next. Nothing is lost if it is drawn otherwise on another
/// launch: no stand-in is ever shown or saved.</para>
///
/// <para>The pools hold no name the game itself can write (its first names, its bynames, its places),
/// so that a stand-in found in the model's text is always one of ours.</para>
/// </summary>
public static class HistoricNameFaking
{
    private static readonly object _lock = new();
    private static WorldHistory? _world;
    private static readonly Dictionary<string, string> _false = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, string> _real = new(StringComparer.Ordinal);
    private static List<string> _men = new(), _women = new(), _places = new();

    /// <summary>Real to false, for a text given to the model. The text itself where no world is published.</summary>
    public static string Fake(string text)
    {
        if (string.IsNullOrEmpty(text) || WorldSites.History is not { } world) return text;
        lock (_lock)
        {
            if (!ReferenceEquals(world, _world)) Begin(world);
            return NameWord.Replace(text, m => StandInFor(m.Value, world) ?? m.Value);
        }
    }

    /// <summary>False to real, for a text the model wrote.</summary>
    public static string Real(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        lock (_lock)
            return _real.Count == 0 ? text : NameWord.Replace(text, m => _real.TryGetValue(m.Value, out var real) ? real : m.Value);
    }

    private static readonly Regex NameWord = new(@"(?<![\p{L}'-])\p{Lu}\p{L}+(?:-\p{Lu}\p{L}+)*", RegexOptions.Compiled);

    private static void Begin(WorldHistory world)
    {
        _world = world;
        _false.Clear();
        _real.Clear();
        var rng = GameRng.Stream("historic-name-faking");
        // Drawn from the end, so shuffled whole here.
        _men    = Men.OrderBy(_ => rng.Next()).ToList();
        _women  = Women.OrderBy(_ => rng.Next()).ToList();
        _places = Places.OrderBy(_ => rng.Next()).ToList();
    }

    private static string? StandInFor(string word, WorldHistory world)
    {
        if (_false.TryGetValue(word, out var known)) return known;
        if (KindOf(word, world) is not { } kind) return null;
        var pool = kind switch { CoinedName.Man => _men, CoinedName.Woman => _women, _ => _places };
        // A run long enough to have named them all: the word goes to the model as it is, as every one did before.
        if (pool.Count == 0) return null;
        string standIn = pool[^1];
        pool.RemoveAt(pool.Count - 1);
        _false[word] = standIn;
        _real[standIn] = word;
        return standIn;
    }

    /// <summary>What a word of a text names, when no reader of English would know it for a name.</summary>
    private static CoinedName? KindOf(string word, WorldHistory world)
        => world.Language.Coined.TryGetValue(word, out var kind) || Empire.Value.TryGetValue(word, out kind) ? kind : null;

    /// <summary>The words of the empire's names, from the lore's own catalogue.</summary>
    private static readonly Lazy<Dictionary<string, CoinedName>> Empire = new(() =>
    {
        var words = new Dictionary<string, CoinedName>(StringComparer.Ordinal);
        void Add(string name, CoinedName first)
        {
            var of = first;
            foreach (Match m in NameWord.Matches(name))
            {
                // A faith ("Adswarism", "Early Qothism") stays what it is: called Elmford, it would be a town.
                if (!PlainWords.Contains(m.Value) && !m.Value.EndsWith("ism", StringComparison.Ordinal) && !m.Value.EndsWith("ist", StringComparison.Ordinal))
                    words.TryAdd(m.Value, of);
                of = CoinedName.Thing;   // after a given name, a house's
            }
        }
        var lore = EmpireLore.Instance;
        foreach (var f in lore.Figures) Add(f.Name, f.Sex == Sex.Female ? CoinedName.Woman : CoinedName.Man);
        foreach (var i in lore.Factions.Cast<HistoricInfo>().Concat(lore.Religions).Concat(lore.Worlds).Concat(lore.Places).Concat(lore.Wars))
            Add(i.Name, CoinedName.Thing);
        foreach (var (name, of) in ImperialNames.All) words.TryAdd(name, of);
        return words;
    });

    /// <summary>
    /// The English words in the empire's names. One missing from here is given a stand-in like a coined
    /// name, and given back like one: the model reads "Elmford" where it might have read "Hearths".
    /// </summary>
    private static readonly HashSet<string> PlainWords = new((
        "Awakened Baron Black Blue Brief Convener Descended Editor Elder Eldest Emperor Empress Fallen First Giant God Golden Governor "
      + "Grand Grieving Harbourer Hero Hesitant House Indulgent Inquisitor Keeper King Knight Lame Last Long-Armed Matriarch Mother "
      + "Patience Prince Princess Queen Red Regent Restorer Salt Salter Seagull Silent Sister Springs Steam Tide-King Warden Well White "
      + "Witch II III IV VI VII VIII IX XI XII XIII Ash Blank Blind Brick Cells Chapel Children Coalition Commonwealth Cosmic Council "
      + "Early Empire Faith Far Figurative Foundling Genesive Green Guard Guild Guildyards Half-Elves Hand Hearths Hook Houses Imperial "
      + "Inland Inquisition Keep Kingdom Knights Lay League Lodges Lore Mark New Northern Old Palace Pearls Physicians Plain Plebeian "
      + "Principative Principian Pyramids Rede Regency Republic Salts Sea Seas Senate Stillness Thirty-Three Throw Ticklers Tower "
      + "Transport Tribunal Tribunals Wakeful War Wars The").Split(' '), StringComparer.Ordinal);

    // ── Pools ───────────────────────────────────────────────────────────────────
    // Names any model spells, none of them in NameFaking's pools or anywhere in the game's own
    // name data; --forbidden-words-audit checks both, and that no word of the world is one.

    public static readonly string[] Men = (
        "Godfrey Ralph Geoffrey Gilbert Rupert Humphrey Reginald Conrad Bernard Clement Martin Lucas Adrian Felix Julian Basil Cecil "
      + "Cyril Ernest Eugene Giles Hector Horace Hubert Jacob Jerome Leopold Magnus Maurice Oliver Owen Percy Quentin Rodney Rufus "
      + "Sebastian Tobias Wilfred Barnaby Duncan Malcolm Angus Leon Hugo Otto Boris Silas Ezra Caleb Dominic Fabian Alan Bruce Craig "
      + "Clive Colin Derek Desmond Donald Eric Gavin Gordon Graham Howard Leslie Lionel Neville Nigel Norris Rory Ross Stuart Terence "
      + "Trevor Vernon Lewis Clifford Cameron Calvin Curtis Damian Dexter Elliot Floyd Fergus Gareth Irving Joel Luther Marvin Melvin "
      + "Morris Nolan Otis Preston Randall Reuben Roderick Ronan Sidney Spencer Travis Trent Wallace Wesley").Split(' ');

    public static readonly string[] Women = (
        "Agatha Cecilia Clara Cordelia Dorothy Eliza Elizabeth Ella Eloise Esther Eva Geraldine Gertrude Gwendolyn Helena Henrietta "
      + "Imogen Irene Isabel Josephine Juliana Lillian Lucy Lydia Mabel Marjorie Matilda Miranda Miriam Monica Muriel Nora Penelope "
      + "Philippa Phyllis Priscilla Rosalind Ruth Sabrina Selina Sybil Sylvia Tabitha Theresa Thelma Ursula Vivian Yvonne Bridget "
      + "Caroline Catherine Doris Eileen Elaine Enid Erica Fiona Freda Gillian Gloria Greta Heidi Ida Jane Jill Joanna Joyce Leah "
      + "Lorna Lorraine Loretta Maureen Mavis Maxine Molly Naomi Natalie Norma Olga Paula Pauline Rhoda Rita Roberta Rosalie Sheila "
      + "Stella Tamara Tessa Tina Vera Wanda Wendy Wilma").Split(' ');

    public static readonly string[] Places =
        (from front in "Elm Ald Win West Nor Sut Hol Brant Lang Mar Wal Kirk Swin Stan Ever Hen Dun Cray Lyn Pem Rad Tar Chel Bel".Split(' ')
         from end in "ford ton ham by wick field worth bury stead well mere dale combe ley".Split(' ')
         select front + end).ToArray();
}
