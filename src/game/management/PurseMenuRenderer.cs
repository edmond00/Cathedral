using System;
using System.Collections.Generic;
using System.Linq;
using OpenTK.Mathematics;
using Cathedral.Terminal;
using Cathedral.Terminal.Utils;
using Cathedral.Game.Economy;
using Cathedral.Game.Narrative;

namespace Cathedral.Game.Management;

/// <summary>
/// Renders the Purse management tab: the party's coin, which every member spends alike.
///
/// <para>Every coinage struck in the world today is a card — the one spoken where the party stands
/// first, then the others in the order <see cref="Money.Systems"/> lists them — and every coin of it
/// a row, held or not: a coin the party has none of is drawn grey, so the purse also says what money
/// the world uses. A card stands alone on its row, the full width, while they all fit; a world of many
/// coinages (three to ten, of two to six coins) has them two to a row, at most five rows of cards, so
/// the tab never scrolls.</para>
///
/// <para>No worth in base coins is shown anywhere — that is the game's ledger, not the player's.
/// What a coin is worth against the next smaller one of its coinage is lore and is shown
/// ("= 12 pellets").</para>
///
/// Layout (cols 17-98): title rows 1-2, a summary row, the cards from row 7, a footer at 97.
/// </summary>
public sealed class PurseMenuRenderer
{
    private readonly TerminalHUD _terminal;

    private const int AreaLeft  = 17;
    private const int CardsTop  = 7;
    private const int CardW     = 39;
    private const int WideW     = 76;
    private const int CardGap   = 2;
    private const int FooterRow = 97;

    private static readonly Vector4 Bg           = Config.Colors.Black;
    private static readonly Vector4 TitleColor   = Config.Colors.DarkYellowGrey;
    private static readonly Vector4 SepColor     = Config.Colors.DarkGray35;
    private static readonly Vector4 LocalBorder  = Config.Colors.DarkYellow;
    private static readonly Vector4 OtherBorder  = Config.Colors.DarkGray40;
    private static readonly Vector4 LocalName    = Config.Colors.GoldYellow;
    private static readonly Vector4 OtherName    = Config.Colors.LightGray75;
    private static readonly Vector4 HereColor    = Config.Colors.MediumYellow;
    private static readonly Vector4 RealmColor   = Config.Colors.MediumGray50;
    private static readonly Vector4 CoinName     = Config.Colors.LightGray85;
    private static readonly Vector4 CountColor   = Config.Colors.BrightYellow;
    private static readonly Vector4 RateColor    = Config.Colors.MediumGray50;
    private static readonly Vector4 EmptyColor   = Config.Colors.DarkGray35;
    private static readonly Vector4 NoteColor    = Config.Colors.MediumGray50;
    private static readonly Vector4 SummaryColor = Config.Colors.LightGray75;

    public PurseMenuRenderer(TerminalHUD terminal) => _terminal = terminal;

    public void Render(Party party)
    {
        int width = Config.Terminal.MainWidth - AreaLeft;
        _terminal.FillRect(AreaLeft, 0, width, Config.Terminal.MainHeight, ' ', Bg, Bg);

        const string title = "P U R S E";
        _terminal.Text(AreaLeft + (width - title.Length) / 2, 1, title, TitleColor, Bg);
        for (int x = AreaLeft; x < Config.Terminal.MainWidth; x++)
            _terminal.SetCell(x, 2, '─', SepColor, Bg);

        var systems = Money.Systems;
        var local   = Money.LocalSystem;
        var held    = party.Holdings();
        int coins   = held.Sum(h => h.Count);
        string summary = coins == 0
            ? "The party's purse is empty."
            : $"The party holds {coins} coin{(coins == 1 ? "" : "s")} of {held.Count} kind{(held.Count == 1 ? "" : "s")}, shared by every member.";
        _terminal.Text(AreaLeft + (width - summary.Length) / 2, 4, summary, SummaryColor, Bg);

        // One wide card a row while they all fit, two narrow ones a row otherwise (a world of many
        // coinages); a lone last card stands in the left column.
        int wideRows = systems.Sum(c => CardHeight(c) + 1);
        bool wide = CardsTop + wideRows <= FooterRow - 2;
        int y = CardsTop;
        if (wide)
        {
            int x0 = AreaLeft + (width - WideW) / 2;
            foreach (var sys in systems)
            {
                int h = CardHeight(sys);
                RenderCard(sys, sys == local, party, x0, y, h, WideW);
                y += h + 1;
            }
        }
        else
        {
            int rowW = CardW * 2 + CardGap;
            int x0   = AreaLeft + (width - rowW) / 2;
            for (int i = 0; i < systems.Count; i += 2)
            {
                int h = 0;
                for (int k = 0; k < 2 && i + k < systems.Count; k++)
                    h = Math.Max(h, CardHeight(systems[i + k]));
                for (int k = 0; k < 2 && i + k < systems.Count; k++)
                    RenderCard(systems[i + k], systems[i + k] == local, party, x0 + k * (CardW + CardGap), y, h, CardW);
                y += h + 1;
            }
        }

        for (int x = AreaLeft + 1; x < Config.Terminal.MainWidth - 1; x++)
            _terminal.SetCell(x, FooterRow - 1, '─', SepColor, Bg);
        int pct = (int)Math.Round(Money.ForeignRate * 100);
        string footer = $"A trader takes the coin of another coinage at {pct}% of its worth.";
        _terminal.Text(AreaLeft + Math.Max(1, (width - footer.Length) / 2), FooterRow, Clip(footer, width - 2), NoteColor, Bg);
    }

    /// <summary>Border, name in the top border, the realms row, a blank, the coins, the bottom border.</summary>
    private static int CardHeight(CoinSystem s) => s.Coins.Count + 4;

    private void RenderCard(CoinSystem s, bool local, Party party, int x, int y, int h, int cardW)
    {
        var border = local ? LocalBorder : OtherBorder;
        _terminal.DrawBox(x, y, cardW, h, BoxStyle.Single, border, Bg);

        // The coinage's name sits in the top border; "here" closes it on the right for the local one.
        string name = $" {s.Name} ";
        string here = local ? " here " : "";
        name = Clip(name, cardW - 4 - here.Length);
        _terminal.Text(x + 2, y, name, local ? LocalName : OtherName, Bg);
        if (here.Length > 0) _terminal.Text(x + cardW - 2 - here.Length, y, here, HereColor, Bg);

        // Who strikes it, or where it was last spoken.
        var realms = Money.RealmsUsing(s);
        string spoken = realms.Count switch
        {
            0 => "no realm strikes it now",
            1 => $"struck in {realms[0]}",
            2 => $"struck in {realms[0]} and {realms[1]}",
            _ => $"struck in {realms[0]} and {realms.Count - 1} other realms",
        };
        if (spoken.Length > cardW - 4) spoken = realms.Count == 1 ? Clip(spoken, cardW - 4) : $"struck in {realms.Count} realms";
        _terminal.Text(x + 2, y + 1, Clip(spoken, cardW - 4), RealmColor, Bg);

        // Count first, then the coin, then what it is in the next smaller coin of its coinage:
        //   " 12 ◉ scutes       = 12 pellets"
        int row = y + 3;
        for (int i = s.Coins.Count - 1; i >= 0; i--, row++)   // largest first, as a purse is counted
        {
            var coin = s.Coins[i];
            int n = party.Get(coin);
            bool has = n > 0;
            string count = has ? (n > 999 ? "999+" : $"{n}") : "·";
            _terminal.Text(x + 5 - count.Length, row, count, has ? CountColor : EmptyColor, Bg);
            _terminal.SetCell(x + 7, row, coin.Glyph, has ? coin.Color : EmptyColor, Bg);
            string label = n == 1 ? coin.Name : coin.Plural;
            _terminal.Text(x + 9, row, Clip(label, 14), has ? CoinName : EmptyColor, Bg);

            string rate = RateOf(s, i);
            if (rate.Length > 0) _terminal.Text(x + 24, row, Clip(rate, cardW > CardW ? 28 : cardW - 26), has ? RateColor : EmptyColor, Bg);
            // On a wide card, what the coin is struck in closes the row: "of salt", "of electrum".
            if (cardW > CardW)
            {
                string stuff = $"of {CoinMaterials.Word(coin.Material)}";
                _terminal.Text(x + cardW - 2 - stuff.Length, row, stuff, EmptyColor, Bg);
            }
        }
    }

    /// <summary>
    /// What a coin is worth in the next smaller coin of its coinage ("= 12 pellets"), or in the
    /// smallest when the two do not divide; nothing for the smallest, or when neither divides.
    /// </summary>
    internal static string RateOf(CoinSystem s, int i)
    {
        if (i == 0) return "";
        var coin = s.Coins[i];
        foreach (var smaller in new[] { s.Coins[i - 1], s.Coins[0] })
            if (smaller.Value < coin.Value && coin.Value % smaller.Value == 0)
            {
                int k = coin.Value / smaller.Value;
                return $"= {k} {(k == 1 ? smaller.Name : smaller.Plural)}";
            }
        return "";
    }

    private static string Clip(string s, int max) => s.Length <= max ? s : max <= 1 ? s[..Math.Max(0, max)] : s[..(max - 1)] + "…";
}
