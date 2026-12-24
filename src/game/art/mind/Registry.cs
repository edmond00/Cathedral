#nullable disable
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.MindArt;

public static partial class Minds
{
    static Dictionary<string, MindRecipe> _byId;

    /// <summary>
    /// The recipe a mind is drawn from: its own (<see cref="All"/>, or a work of its medium, <see cref="Works"/>), else its sigil
    /// (<see cref="MindTable"/>), else one made up from its id, which <c>--mind-art-audit</c> fails.
    /// <paramref name="text"/> is what is said of the mind (its menu description): a sigil's page,
    /// in the Folio frame, is written with it. A hand-drawn mind keeps the words written for it.
    /// </summary>
    public static MindRecipe For(string id, string name, string text = null)
    {
        _byId ??= All.Concat(Works).ToDictionary(m => m.Id);
        if (_byId.TryGetValue(id, out var m)) return m;
        return Sigils.Recipe(id, name, MindTable.All.TryGetValue(id, out var s) ? s : Fallback(id), PageText(text));
    }

    /// <summary>
    /// The first two sentences of what is said of a mind: the page's words. Two and no more, because
    /// one mind's description is built from the run (the childhood folds what it lived into its own
    /// after them), and a picture is the same in every run.
    /// </summary>
    public static string PageText(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";
        int end = -1;
        for (int n = 0; n < 2; n++)
        {
            int i = text.IndexOf(". ", end + 1, StringComparison.Ordinal);
            if (i < 0) return text.Trim();
            end = i;
        }
        return text[..(end + 1)].Trim();
    }

    /// <summary>Whether the mind has a picture of its own or a sigil in the table.</summary>
    public static bool Known(string id)
    {
        _byId ??= All.Concat(Works).ToDictionary(m => m.Id);
        return _byId.ContainsKey(id) || MindTable.All.ContainsKey(id);
    }

    /// <summary>A sigil from nothing but the id: so a mind added without a line in the table still has a picture.</summary>
    public static Sigil Fallback(string id)
    {
        var r = new Rng(Hash(id));
        var drawn = Symbols.Drawn.OrderBy(s => s).ToArray();
        var grounds = Enum.GetValues<Ground>();
        // An abstract frame: a concrete one says something of the mind, and nothing is known of this one.
        var frames = Enum.GetValues<Frame>().Where(f => !Frames.IsNamedOnly(f)).ToArray();
        var hues = new[] { Hue.Gold, Hue.Purple, Hue.Grey };
        int main = r.I(0, 3);
        return new Sigil(drawn[r.I(0, drawn.Length)], grounds[r.I(0, grounds.Length)],
            hues[main], hues[(main + r.I(1, 3)) % 3], frames[r.I(0, frames.Length)]);
    }

    /// <summary>The seed of a mind's picture: FNV-1a over its id, the same in every process.</summary>
    public static uint Hash(string id)
    {
        uint seed = 2166136261u;
        foreach (char ch in id) seed = (seed ^ ch) * 16777619u;
        return seed;
    }
}
