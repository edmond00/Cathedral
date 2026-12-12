using System.Text.RegularExpressions;

namespace Cathedral.Game.Economy;

/// <summary>
/// Resolves coin tokens in authored text against the coinage of the place the protagonist stands in.
/// <c>{coin:high|middle|low}</c> gives the coin's name ("aquila"); <c>{a-coin:…}</c> gives it with its
/// article ("an aquila"). Childhood memories are written with these so that the coin a memory names is
/// a coin of the start realm, and the coin it grants is the same one (<see cref="CoinSystem.AtRank"/>).
/// </summary>
public static class CoinWords
{
    private static readonly Regex Token = new(@"\{(a-)?coin:(high|middle|low)\}", RegexOptions.Compiled);

    public static CoinRank RankOf(string word) => word switch
    {
        "high"   => CoinRank.Highest,
        "middle" => CoinRank.Middle,
        _        => CoinRank.Lowest,
    };

    public static string Resolve(string text)
    {
        if (string.IsNullOrEmpty(text) || text.IndexOf('{') < 0) return text;
        var system = Money.LocalSystem;
        return Token.Replace(text, m =>
        {
            var coin = system.AtRank(RankOf(m.Groups[2].Value));
            return m.Groups[1].Success ? coin.WithArticle() : coin.Name;
        });
    }
}
