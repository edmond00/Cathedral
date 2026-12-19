using System;
using System.Collections.Generic;
using System.Linq;
using OpenTK.Mathematics;
using Cathedral.Terminal;
using Cathedral.Game.Economy;
using Cathedral.Game.Narrative;
using Cathedral.Game.Npc;
using Cathedral.Game.Npc.Trade;

namespace Cathedral.Game.Management;

/// <summary>
/// Buy/sell menu, rendered as a centered bordered box (black interior, transparent surround so the
/// 3D world stays visible behind it). Two halves, one payment:
///
/// <list type="bullet">
/// <item><b>The basket</b>: buying, the NPC's catalogue; selling, whatever the party member carries
/// that is made, even in part, of the materials the NPC buys (<see cref="NpcBuying"/>), the most
/// wanted first, each with the share of it they want ("all", "1/2", "1/3"): a thing partly of other
/// stuff fetches that share of its worth. A quantity is staged per line with −/+. Validates
/// inventory space (buying) and owned quantity (selling). No price is shown: what a thing costs is
/// reckoned in base coins, which the player never sees. A long list pages.</item>
/// <item><b>The coins</b>: one slider per coin type — the coins the party holds when buying (what it
/// offers), the coins of the local coinage when selling (what it asks). The offer, in base coins, must
/// reach the basket's price to buy; the asking must not pass it to sell. A foreign coin counts at
/// <see cref="Money.ForeignRate"/> of its worth. What is overpaid is lost: no change is given.</item>
/// </list>
///
/// <para>Between the two stands a vague scale (far short … lavish when buying, outrageous … a gift
/// when selling): the one reading of the hidden price the player is given. It is purple while the
/// trader would refuse and gold once they would take it, and CONFIRM is lit only then.</para>
///
/// <para>The coin sliders flow into two columns, grouped under their coinage, and page when they
/// overflow — a party that has crossed half the world may hold a dozen kinds of coin.</para>
///
/// ESC is NOT handled here — the launcher opens the pause menu.
/// </summary>
public sealed class TradeMenuRenderer
{
    // ── Layout ────────────────────────────────────────────────────
    private const int BoxW      = 78;
    private const int ButtonGap = 6;

    // Basket columns, relative to the box's left edge.
    private const int NameOff  = 3;
    private const int MinusOff = 46;
    private const int QtyOff   = 50;
    private const int PlusOff  = 54;
    private const int OwnedOff = 62;
    private const int ShareOff = 69;
    /// <summary>The most basket lines shown at once; a longer list pages.</summary>
    private const int MaxBasketRows = 20;

    // Coin columns: two of them, each a header or a slider row.
    private const int ColW       = 36;
    private static readonly int[] ColOff = { 3, 40 };
    // Within a column: glyph, name, held, [-], bar, [+], count.
    private const int CGlyph = 0, CName = 2, CNameW = 12, CHeld = 15, CMinus = 19, CBar = 22, BarW = 7, CPlus = 29, CCount = 33;
    private const int MaxColRows = 10;

    // ── Colours ───────────────────────────────────────────────────
    private static readonly Vector4 Outside   = Config.Colors.Transparent;   // world shows through
    private static readonly Vector4 Bg        = Config.Colors.Black;
    private static readonly Vector4 Border    = Config.Colors.DarkYellowGrey;
    private static readonly Vector4 Title     = Config.Colors.BrightYellow;
    private static readonly Vector4 Label     = Config.Colors.MediumGray60;
    private static readonly Vector4 Value     = Config.Colors.LightGray75;
    private static readonly Vector4 Sep       = Config.Colors.DarkGray35;
    private static readonly Vector4 Faint     = Config.Colors.DarkGray35;
    private static readonly Vector4 RowHovBg  = Config.Colors.DarkGray20;
    private static readonly Vector4 BtnFg     = Config.TravelUI.ClearButtonTextColor;
    private static readonly Vector4 BtnBg     = Config.TravelUI.ClearButtonBackgroundColor;
    private static readonly Vector4 BtnHovFg  = Config.TravelUI.ClearButtonHoverTextColor;
    private static readonly Vector4 BtnHovBg  = Config.TravelUI.ClearButtonHoverBackgroundColor;
    // A hovered −/+ sits on a lit row, so it takes the strongest pair to stand out from it.
    private static readonly Vector4 StepHovFg = Config.TravelUI.TravelButtonHoverTextColor;
    private static readonly Vector4 StepHovBg = Config.TravelUI.TravelButtonHoverBackgroundColor;
    private static readonly Vector4 OkFg      = Config.TravelUI.TravelButtonTextColor;
    private static readonly Vector4 OkBg      = Config.TravelUI.TravelButtonBackgroundColor;
    private static readonly Vector4 OkHovBg   = Config.TravelUI.TravelButtonHoverBackgroundColor;
    private static readonly Vector4 Disabled  = Config.Colors.DarkGray40;
    private static readonly Vector4 Warning   = Config.Colors.LightPurple;
    private static readonly Vector4 Accept    = Config.Colors.GoldYellow;
    private static readonly Vector4 Refuse    = Config.Colors.BrightPurple;
    private static readonly Vector4 AcceptBg  = new(0.20f, 0.16f, 0.04f, 1f);   // a near-black with a gold cast
    private static readonly Vector4 RefuseBg  = new(0.16f, 0.05f, 0.17f, 1f);   // a near-black with a purple cast
    private static readonly Vector4 BarEmpty  = Config.Colors.DarkGray35;

    /// <summary>The vague scale, worst to best for the player, and the ratio of offer to price each starts at.</summary>
    private static readonly (string Word, double From)[] BuyScale =
    {
        ("far short", 0.0), ("short", 0.5), ("nearly", 0.9), ("fair", 1.0), ("generous", 1.2), ("lavish", 1.6),
    };

    /// <summary>The selling scale, by the ratio of asking to price; acceptable up to "fair".</summary>
    private static readonly (string Word, double From)[] SellScale =
    {
        ("a gift", 0.0), ("cheap", 0.5), ("fair", 0.85), ("nearly", 1.0 + 1e-9), ("too much", 1.2), ("outrageous", 1.6),
    };

    // ── Dependencies ──────────────────────────────────────────────
    private readonly TerminalHUD     _terminal;
    private readonly PartyMember     _member;
    private readonly Party           _party;
    private readonly NpcEntity       _npc;
    private readonly TradeMode       _mode;
    private readonly NpcTradeCatalog? _catalog;
    private readonly NpcBuying?      _buying;
    private readonly List<TradeOffer> _offers;
    private readonly int[]           _staged;
    private readonly CoinSystem      _local;
    private readonly List<Coin>      _coins;
    private readonly int[]           _offered;

    // ── State ─────────────────────────────────────────────────────
    private string _message = string.Empty;
    private int    _hoverMouseX = -1, _hoverMouseY = -1;
    private int    _page;
    private int    _pageCount = 1;   // as the pager last drew it
    private int    _basketPage;
    private int    _basketRows = MaxBasketRows;   // as the basket last drew it

    // Box geometry + hit rects, computed each Render and reused by hit-testing.
    private int _boxX, _boxY, _boxH;
    private int _rowY0 = int.MinValue;
    private int _buttonsRow = int.MinValue;
    private int _leaveX0, _leaveX1;
    private int _confirmX0, _confirmX1;
    private int _pagerRow = int.MinValue, _prevX0, _prevX1, _nextX0, _nextX1;
    private int _basketPagerRow = int.MinValue, _bPrevX0, _bPrevX1, _bNextX0, _bNextX1;
    /// <summary>Where each coin's slider row was drawn this frame: (coin index, x of its column, y).</summary>
    private readonly List<(int Coin, int X, int Y)> _coinRows = new();

    /// <summary>Set once the player confirms or leaves the menu.</summary>
    public bool IsComplete { get; private set; }

    /// <summary>Presses LEAVE, for <c>--cli</c>: closes the menu without settling anything.</summary>
    public void CliLeave() => IsComplete = true;

    public TradeMenuRenderer(TerminalHUD terminal, Protagonist protagonist, NpcEntity npc, TradeMode mode)
    {
        _terminal = terminal;
        _member   = protagonist;
        _party    = protagonist.Party;
        _npc      = npc;
        _mode     = mode;
        _catalog  = mode == TradeMode.Buy ? npc.BuyCatalog : null;
        _buying   = mode == TradeMode.Sell ? npc.Buying : null;
        // Selling, the lines are read off what is carried as the menu opens: nothing is acquired or
        // given away while it stands, so the reading holds until CONFIRM.
        _offers   = _catalog?.Offers.ToList() ?? _buying?.OffersFor(protagonist) ?? new List<TradeOffer>();
        _staged   = new int[_offers.Count];
        _local    = Money.LocalSystem;
        _coins    = CoinsOnOffer();
        _offered  = new int[_coins.Count];
    }

    private IReadOnlyList<TradeOffer> Offers => _offers;

    /// <summary>The first basket line on the page shown, and how many are shown.</summary>
    private int BasketFirst => _basketPage * _basketRows;
    private int BasketShown => Math.Clamp(Offers.Count - BasketFirst, 0, _basketRows);
    private int BasketPages => Math.Max(1, (Offers.Count + _basketRows - 1) / _basketRows);

    /// <summary>
    /// The coins a slider is given for. Buying: every coin the party holds, the local coinage first,
    /// then the others in the order the purse lists them. Selling: the local coinage's, since a trader
    /// pays in their own money.
    /// </summary>
    private List<Coin> CoinsOnOffer()
    {
        if (_mode == TradeMode.Sell) return _local.Coins.ToList();
        var order = Money.Systems.ToList();
        int Rank(CoinSystem s) { int i = order.IndexOf(s); return s == _local ? -1 : i < 0 ? order.Count : i; }
        return _party.Holdings()
                     .Where(h => h.Count > 0)
                     .Select(h => h.Coin)
                     .OrderBy(c => Rank(c.System!)).ThenBy(c => c.System!.Name).ThenBy(c => c.Value)
                     .ToList();
    }

    // ═══════════════════════════════════════════════════════════════
    // The reckoning — what the basket costs, what the coins are worth, and the word between them
    // ═══════════════════════════════════════════════════════════════

    /// <summary>The basket's price in base coins. Never shown.</summary>
    public int Price => Offers.Select((o, i) => o.UnitPrice * _staged[i]).Sum();

    /// <summary>The coins on the sliders, in base coins as this trader reckons them (foreign at a loss).</summary>
    public int OfferWorth => Money.WorthTo(_coins.Select((c, i) => (c, _offered[i])), _local);

    /// <summary>Whether the trader would take the exchange as it stands.</summary>
    public bool Acceptable => Price > 0 && (_mode == TradeMode.Buy ? OfferWorth >= Price : OfferWorth <= Price);

    /// <summary>The scale's word for the exchange as it stands, or null with nothing in the basket.</summary>
    public string? Word => ScaleIndex() is int i ? Scale[i].Word : null;

    private (string Word, double From)[] Scale => _mode == TradeMode.Buy ? BuyScale : SellScale;

    private int? ScaleIndex()
    {
        int price = Price;
        if (price <= 0) return null;
        double r = OfferWorth / (double)price;
        if (_mode == TradeMode.Buy && OfferWorth >= price && r < 1.0) r = 1.0;   // rounding never makes a fair offer "nearly"
        int idx = 0;
        for (int i = 0; i < Scale.Length; i++) if (r >= Scale[i].From) idx = i;
        // A sale asked at exactly the price is fair, and one coin over it is not.
        if (_mode == TradeMode.Sell && OfferWorth > price && idx < 3) idx = 3;
        if (_mode == TradeMode.Sell && OfferWorth <= price && idx > 2) idx = 2;
        return idx;
    }

    /// <summary>How many of a coin its slider runs to.</summary>
    private int MaxOf(int c)
    {
        if (_mode == TradeMode.Buy) return Math.Min(999, _party.Get(_coins[c]));
        // Asking runs to a little past the price, so "too much" can be reached; never further.
        int price = Price;
        if (price <= 0) return 0;
        return Math.Min(999, (int)Math.Ceiling(price * 1.6 / _coins[c].Value));
    }

    /// <summary>The most this party could pay with everything it holds, as this trader reckons it.</summary>
    private int Wealth => Money.WorthTo(_party.Holdings(), _local);

    private void ClampOffer()
    {
        for (int c = 0; c < _coins.Count; c++) _offered[c] = Math.Clamp(_offered[c], 0, MaxOf(c));
    }

    // ═══════════════════════════════════════════════════════════════
    // Input
    // ═══════════════════════════════════════════════════════════════

    public void OnMouseMove(int x, int y) { _hoverMouseX = x; _hoverMouseY = y; }

    /// <summary>
    /// Stable identity of the clickable element under (x, y), or null when there is none — the same
    /// contract <c>SettingsMenuRenderer.GetHoveredControlId</c> has, so the controller's one
    /// "tick when the hovered element changes" rule covers this screen too.
    ///
    /// <para>Mirrors <see cref="OnMouseClick"/>'s regions exactly. Anything that grows a click target
    /// there needs a case here, or that target goes quiet.</para>
    /// </summary>
    public string? GetHoveredControlId(int x, int y)
    {
        if (y == _buttonsRow)
        {
            // A dim CONFIRM and a pager arrow at its end do nothing, and are silent with it.
            if (_confirmX0 != int.MinValue && x >= _confirmX0 && x < _confirmX1) return CanConfirm() ? "trade:confirm" : null;
            if (x >= _leaveX0 && x < _leaveX1) return "trade:leave";
        }
        if (y == _pagerRow)
        {
            if (x >= _prevX0 && x < _prevX1) return _page > 0 ? "trade:page-prev" : null;
            if (x >= _nextX0 && x < _nextX1) return _page < _pageCount - 1 ? "trade:page-next" : null;
        }
        if (y == _basketPagerRow)
        {
            if (x >= _bPrevX0 && x < _bPrevX1) return _basketPage > 0 ? "trade:basket-prev" : null;
            if (x >= _bNextX0 && x < _bNextX1) return _basketPage < BasketPages - 1 ? "trade:basket-next" : null;
        }

        if (BasketLineAt(y) is int i)
        {
            if (x >= _boxX + MinusOff && x < _boxX + MinusOff + 3) return _staged[i] > 0 ? $"trade:minus:{i}" : null;
            if (x >= _boxX + PlusOff  && x < _boxX + PlusOff  + 3) return CanIncrement(i) ? $"trade:plus:{i}" : null;
        }

        foreach (var (c, cx, cy) in _coinRows)
        {
            if (y != cy) continue;
            if (x >= cx + CMinus && x < cx + CMinus + 3) return $"trade:coin-minus:{c}";
            if (x >= cx + CPlus  && x < cx + CPlus  + 3) return $"trade:coin-plus:{c}";
            if (x >= cx + CBar   && x < cx + CBar + BarW) return $"trade:coin-bar:{c}:{x - cx - CBar}";
        }

        return null;
    }

    public void OnMouseClick(int x, int y)
    {
        if (y == _buttonsRow)
        {
            if (x >= _confirmX0 && x < _confirmX1)
            {
                if (CanConfirm()) ApplyAndClose();
                return;
            }
            if (x >= _leaveX0 && x < _leaveX1) { IsComplete = true; return; }
        }
        if (y == _pagerRow)
        {
            if (x >= _prevX0 && x < _prevX1) { _page = Math.Max(0, _page - 1); return; }
            if (x >= _nextX0 && x < _nextX1) { _page++; return; }
        }
        if (y == _basketPagerRow)
        {
            if (x >= _bPrevX0 && x < _bPrevX1) { _basketPage = Math.Max(0, _basketPage - 1); return; }
            if (x >= _bNextX0 && x < _bNextX1) { _basketPage = Math.Min(BasketPages - 1, _basketPage + 1); return; }
        }

        if (BasketLineAt(y) is int i)
        {
            if (x >= _boxX + MinusOff && x < _boxX + MinusOff + 3) { Decrement(i); return; }
            if (x >= _boxX + PlusOff  && x < _boxX + PlusOff  + 3) { Increment(i); return; }
        }

        foreach (var (c, cx, cy) in _coinRows)
        {
            if (y != cy) continue;
            if (x >= cx + CMinus && x < cx + CMinus + 3) { SetOffered(c, _offered[c] - 1); return; }
            if (x >= cx + CPlus  && x < cx + CPlus  + 3) { SetOffered(c, _offered[c] + 1); return; }
            if (x >= cx + CBar && x < cx + CBar + BarW)
            {
                // A cell of the bar stands for a share of the slider's run: the last cell is all of it.
                int k = x - cx - CBar;
                int max = MaxOf(c);
                SetOffered(c, (int)Math.Round((k + 1) * max / (double)BarW));
                return;
            }
        }
    }

    /// <summary>The basket line drawn on row <paramref name="y"/>, or null.</summary>
    private int? BasketLineAt(int y)
    {
        int k = y - _rowY0;
        return k >= 0 && k < BasketShown ? BasketFirst + k : null;
    }

    /// <summary>The wheel over a coin's row moves its slider one coin.</summary>
    public void OnMouseWheel(float delta)
    {
        foreach (var (c, cx, cy) in _coinRows)
            if (_hoverMouseY == cy && _hoverMouseX >= cx && _hoverMouseX < cx + ColW)
            {
                SetOffered(c, _offered[c] + (delta > 0 ? 1 : -1));
                return;
            }
    }

    private void SetOffered(int c, int n)
    {
        _offered[c] = Math.Clamp(n, 0, MaxOf(c));
        _message = string.Empty;
    }

    private void Decrement(int i)
    {
        if (_staged[i] > 0) _staged[i]--;
        ClampOffer();
        _message = string.Empty;
    }

    private void Increment(int i)
    {
        var offer = Offers[i];
        if (_mode == TradeMode.Buy)
        {
            if (Price + offer.UnitPrice > Wealth)
            {
                _message = "All your coin together would not pay for more.";
                return;
            }
            if (!FitsWith(WithExtra(i)))
            {
                _message = $"No room in your inventory for another {offer.Prototype.DisplayName.ToLowerInvariant()}.";
                return;
            }
            _staged[i]++;
            _message = string.Empty;
        }
        else // Sell
        {
            int sellable = Have(offer);
            if (_staged[i] >= sellable)
            {
                _message = sellable == 0
                    ? $"You carry no {offer.DisplayName.ToLowerInvariant()} to sell."
                    : $"You only carry {sellable} {offer.DisplayName.ToLowerInvariant()}.";
                return;
            }
            _staged[i]++;
            _message = string.Empty;
        }
        ClampOffer();
    }

    private bool CanIncrement(int i) => _mode == TradeMode.Buy
        ? Price + Offers[i].UnitPrice <= Wealth && FitsWith(WithExtra(i))
        : _staged[i] < Have(Offers[i]);

    // ═══════════════════════════════════════════════════════════════
    // CLI
    // ═══════════════════════════════════════════════════════════════

    /// <summary>Stages <paramref name="count"/> of a catalogue line, named by its position, display name or item id, by pressing + and − as a player would.</summary>
    public string CliStage(string name, int count)
    {
        int i = int.TryParse(name, out int at) && at >= 0 && at < Offers.Count ? at : Offers.ToList().FindIndex(o => string.Equals(o.DisplayName, name, StringComparison.OrdinalIgnoreCase)
                                            || string.Equals(o.Prototype.ItemId, name, StringComparison.OrdinalIgnoreCase)
                                            || string.Equals(o.Prototype.DisplayName, name, StringComparison.OrdinalIgnoreCase));
        if (i < 0) return $"error: trade stage — no line \"{name}\" in the {(_mode == TradeMode.Buy ? "catalogue" : "goods they would buy")}";
        while (_staged[i] > count) Decrement(i);
        while (_staged[i] < count && CanIncrement(i)) Increment(i);
        if (_staged[i] < count) { Increment(i); return $"error: trade stage {name} — stopped at {_staged[i]}: {_message}"; }
        return $"ok: trade stage {Offers[i].DisplayName} {_staged[i]}";
    }

    /// <summary>Sets a coin's slider, named by low|middle|high of the local coinage, or by the coin's name, plural or id.</summary>
    public string CliCoin(string name, int count)
    {
        var ranked = name.ToLowerInvariant() switch
        {
            "low"    => _local.AtRank(CoinRank.Lowest),
            "middle" => _local.AtRank(CoinRank.Middle),
            "high"   => _local.AtRank(CoinRank.Highest),
            _        => null,
        };
        int c = ranked != null ? _coins.IndexOf(ranked) : _coins.FindIndex(k => string.Equals(k.Name, name, StringComparison.OrdinalIgnoreCase)
                                   || string.Equals(k.Plural, name, StringComparison.OrdinalIgnoreCase)
                                   || string.Equals(k.Id, name, StringComparison.OrdinalIgnoreCase));
        if (c < 0) return $"error: trade coin — no slider for \"{name}\"";
        SetOffered(c, count);
        return _offered[c] == count ? $"ok: trade coin {_coins[c].Name} {count}"
                                    : $"error: trade coin {_coins[c].Name} — slider runs to {MaxOf(c)}, set to {_offered[c]}";
    }

    /// <summary>Presses CONFIRM; false when it is not lit.</summary>
    public bool CliConfirm()
    {
        if (!CanConfirm()) return false;
        ApplyAndClose();
        return true;
    }

    /// <summary>
    /// The menu by numbers, for <c>inspect trade</c>. The price and the offer's worth are printed here
    /// because a script has to assert the rule, and nothing on screen says either.
    /// </summary>
    public IEnumerable<string> CliLines()
    {
        yield return $"trade mode={_mode.ToString().ToLowerInvariant()} local={_local.Id} price={Price} offer={OfferWorth} "
                   + $"word={(Word ?? "none").Replace(' ', '_')} acceptable={(Acceptable ? "yes" : "no")} confirm={(CanConfirm() ? "lit" : "dim")}"
                   + (_mode == TradeMode.Sell ? $" buys={(_buying == null ? "-" : string.Join(",", _buying.Materials).ToLowerInvariant())}" : "")
                   + $" lines={Offers.Count} page={_basketPage + 1}/{BasketPages}";
        for (int i = 0; i < Offers.Count; i++)
            yield return $"trade line \"{Offers[i].DisplayName}\""
                       + (_mode == TradeMode.Sell
                           ? $" share={TradeMaterials.ShareLabel(Offers[i].Share)}"
                           + $" wants={string.Join(",", _buying!.WantedIn(Offers[i].Prototype, Offers[i].VesselPrototype)).ToLowerInvariant()}"
                           + $"{(_buying.IsOwnLine(Offers[i].Prototype) ? " own-line" : "")} have={Have(Offers[i])}"
                           : "")
                       + $" staged={_staged[i]} unit={Offers[i].UnitPrice}";
        for (int c = 0; c < _coins.Count; c++)
            yield return $"trade coin {_coins[c].Id} name={_coins[c].Name} system={_coins[c].System?.Id} "
                       + $"{(Money.IsLocal(_coins[c], _local) ? "local" : "foreign")} held={_party.Get(_coins[c])} offered={_offered[c]} max={MaxOf(c)}";
    }

    // ═══════════════════════════════════════════════════════════════
    // Validation
    // ═══════════════════════════════════════════════════════════════

    private int[] WithExtra(int i)
    {
        var q = (int[])_staged.Clone();
        q[i]++;
        return q;
    }

    /// <summary>True when every staged bought unit can be placed (virtual inventory simulation).</summary>
    private bool FitsWith(int[] q)
    {
        var v = new VirtualInventory(_member);
        for (int i = 0; i < Offers.Count; i++)
            for (int k = 0; k < q[i]; k++)
                if (!v.TryPlaceOffer(Offers[i])) return false;
        return true;
    }

    /// <summary>How many units of a sell line the member carries, ready to hand over.</summary>
    private int Have(TradeOffer offer) => NpcBuying.StockOf(_member, offer).Count;

    private bool CanConfirm()
    {
        if (Offers.Count == 0) return false;
        if (_staged.All(q => q == 0)) return false;
        if (!Acceptable) return false;
        if (_mode == TradeMode.Buy) return FitsWith(_staged) && _coins.Select((c, i) => _party.CanAfford(c, _offered[i])).All(b => b);
        return true; // selling: capped at increment time
    }

    // ═══════════════════════════════════════════════════════════════
    // Apply
    // ═══════════════════════════════════════════════════════════════

    private void ApplyAndClose()
    {
        if (_mode == TradeMode.Buy)
        {
            // One payment for the whole basket, and no change: what is offered over the price is the
            // trader's. CanConfirm has already checked every coin is held.
            for (int c = 0; c < _coins.Count; c++)
                if (_offered[c] > 0) _party.TrySpend(_coins[c], _offered[c]);
            for (int i = 0; i < Offers.Count; i++)
                for (int k = 0; k < _staged[i]; k++)
                    if (!BuyOne(Offers[i])) break;   // FitsWith said it would fit; a miss here is lost
        }
        else // Sell
        {
            for (int i = 0; i < Offers.Count; i++)
            {
                int toSell = _staged[i];
                if (toSell <= 0) continue;
                foreach (var (primary, vessel) in NpcBuying.StockOf(_member, Offers[i]).Take(toSell))
                {
                    // Remove the contents first: removing the vessel first would take its contents
                    // out of GetAllItems' reach and strand the liquid.
                    if (!_member.RemoveItem(primary)) continue;
                    if (vessel != null) _member.RemoveItem(vessel);
                }
            }
            for (int c = 0; c < _coins.Count; c++)
                if (_offered[c] > 0) _party.Add(_coins[c], _offered[c]);
        }

        IsComplete = true;
    }

    // ═══════════════════════════════════════════════════════════════
    // Render
    // ═══════════════════════════════════════════════════════════════

    /// <summary>One cell of the coin section: a coinage's heading or a coin's slider.</summary>
    private readonly record struct CoinCell(CoinSystem System, int Coin, bool Continued)
    {
        public bool IsHeader => Coin < 0;
    }

    /// <summary>
    /// The coin section laid out as pages of two columns. Each coinage opens with its heading; a
    /// heading is never left alone at the foot of a column, and a coinage that runs over into the next
    /// column is headed again there.
    /// </summary>
    private List<List<List<CoinCell>>> LayCoins(int rows)
    {
        var pages = new List<List<List<CoinCell>>>();
        var page  = new List<List<CoinCell>> { new() };
        void NextColumn()
        {
            if (page.Count == 2) { pages.Add(page); page = new List<List<CoinCell>> { new() }; }
            else page.Add(new List<CoinCell>());
        }

        foreach (var group in _coins.Select((coin, i) => (coin, i)).GroupBy(t => t.coin.System!))
        {
            var col = page[^1];
            int need = 1 + group.Count();                       // the heading and every coin
            // A coinage starts a fresh column when it would not fit whole in what is left of this one
            // but would in a fresh one — or when not even its heading and one coin would fit here.
            if (col.Count > 0 && (col.Count + 1 + need > rows && need <= rows || col.Count + 3 > rows))
            { NextColumn(); col = page[^1]; }
            else if (col.Count > 0) col.Add(new CoinCell(group.Key, -2, false));   // a blank row between coinages
            col.Add(new CoinCell(group.Key, -1, false));
            foreach (var (_, i) in group)
            {
                if (col.Count >= rows)
                {
                    NextColumn();
                    col = page[^1];
                    col.Add(new CoinCell(group.Key, -1, true));
                }
                col.Add(new CoinCell(group.Key, i, false));
            }
        }
        if (page[0].Count > 0) pages.Add(page);
        return pages;
    }

    public void Render()
    {
        // Transparent surround: the (dimmed) 3D world stays visible outside the box.
        _terminal.Fill(' ', Config.Colors.White, Outside);
        _coinRows.Clear();
        _pagerRow = int.MinValue;

        string who = Cathedral.Game.Npc.NpcLabelResolver.ShortLabel(_npc);
        string title = _mode == TradeMode.Buy ? $"Buying from {who}" : $"Selling to {who}";

        if (Offers.Count == 0)
        {
            DrawBox(12);
            int ey = _boxY + 2;
            CenteredInBox(ey++, Truncate(title, BoxW - 4), Title, Bg);
            CenteredInBox(ey++, Truncate(Dealing(), BoxW - 4), Label, Bg);
            DrawSectionBreak(ref ey);
            string none = _mode == TradeMode.Sell && _buying != null
                ? $"You carry nothing of {TradeMaterials.Join(_buying.Materials, "or")}."
                : $"{Cathedral.Game.Npc.NpcLabelResolver.ShortLabelCapitalized(_npc)} has nothing to trade.";
            CenteredInBox(ey++, Truncate(none, BoxW - 4), Label, Bg);
            DrawSectionBreak(ref ey);
            DrawButtons(ey, withConfirm: false);
            return;
        }

        // The basket shows at most MaxBasketRows lines, and pages past that.
        _basketRows = MaxBasketRows;
        _basketPage = Math.Clamp(_basketPage, 0, BasketPages - 1);
        int basketRows = BasketShown;
        bool basketPager = BasketPages > 1;
        _basketPagerRow = int.MinValue;

        // How many rows the coin columns may take: whatever the terminal leaves, up to MaxColRows.
        // Fixed rows: 2 border + 1 blank + title + dealing + reckoned + break(3) + head + rule + blank + break(3)
        //            + blank + section rows + blank + pager? + break(3) + scale + message + rule + blank + buttons + blank.
        const int fixedRows = 24;
        int room = _terminal.Height - 2 - fixedRows - basketRows - (basketPager ? 1 : 0);
        int colRows = Math.Clamp(room, 3, MaxColRows);
        var pages = LayCoins(colRows);
        // Everything fits on one page: lay it again in the shortest columns that still hold it, so the
        // coinages are shared between the two columns rather than piled into the first.
        if (pages.Count == 1)
            for (int r = 3; r < colRows; r++)
            {
                var tighter = LayCoins(r);
                if (tighter.Count == 1) { pages = tighter; break; }
            }
        _page = Math.Clamp(_page, 0, Math.Max(0, pages.Count - 1));
        int sectionRows = pages.Count == 0 ? 1 : Math.Max(1, pages.Max(p => p.Max(c => c.Count)));
        bool pager = pages.Count > 1;

        DrawBox(fixedRows - 2 + basketRows + (basketPager ? 1 : 0) + sectionRows + (pager ? 1 : 0));

        int y = _boxY + 2;
        CenteredInBox(y++, Truncate(title, BoxW - 4), Title, Bg);
        CenteredInBox(y++, Truncate(Dealing(), BoxW - 4), Label, Bg);
        CenteredInBox(y++, Truncate($"reckoned in the {_local.Name.ToLowerInvariant()}", BoxW - 4), Faint, Bg);
        DrawSectionBreak(ref y);

        // ── The basket ──
        _terminal.Text(_boxX + NameOff, y, _mode == TradeMode.Buy ? "Wares" : "Your goods they would take", Label, Bg);
        _terminal.Text(_boxX + QtyOff - 1, y, "Qty", Label, Bg);
        if (_mode == TradeMode.Sell)
        {
            _terminal.Text(_boxX + OwnedOff, y, "Have", Label, Bg);
            _terminal.Text(_boxX + ShareOff, y, "Worth", Label, Bg);
        }
        y++;
        DrawSeparator(y++);
        y++;
        _rowY0 = y;
        for (int k = 0; k < basketRows; k++) RenderOfferRow(BasketFirst + k, y++);
        if (basketPager) RenderBasketPager(y++);

        // ── The coins ──
        DrawSectionBreak(ref y, _mode == TradeMode.Buy ? "YOUR OFFER" : "YOUR ASKING");
        if (pages.Count == 0)
            CenteredInBox(y, _mode == TradeMode.Buy ? "Your purse is empty." : "Nothing to ask for.", Faint, Bg);
        else
            for (int col = 0; col < pages[_page].Count; col++)
            {
                int cy = y;
                foreach (var cell in pages[_page][col]) RenderCoinCell(cell, _boxX + ColOff[col], cy++);
            }
        y += sectionRows;
        if (pager) RenderPager(y++, pages.Count);

        // ── The word, the message, the buttons ──
        DrawSectionBreak(ref y);
        RenderScale(y++);
        if (_message.Length > 0) CenteredInBox(y, Truncate(_message, BoxW - 4), Warning, Bg);
        else if (HoveredSellHint() is { } hint) CenteredInBox(y, Truncate(hint, BoxW - 4), Label, Bg);
        y++;
        DrawSeparator(y++);
        y++;
        DrawButtons(y, withConfirm: true);
    }

    private void RenderOfferRow(int i, int y)
    {
        var offer = Offers[i];

        // The row lights only while one of its −/+ buttons is under the cursor — the only clickable
        // part of it — so the line the click will change is easy to read across.
        bool rowHov = _hoverMouseY == y && (OverStepButton(_boxX + MinusOff) || OverStepButton(_boxX + PlusOff));
        Vector4 bg = rowHov ? RowHovBg : Bg;
        _terminal.FillRect(_boxX + 1, y, BoxW - 2, 1, ' ', Value, bg);

        // The offer's own name, not the item's: a bundle is sold as "bottle of ale".
        _terminal.Text(_boxX + NameOff, y, Truncate(offer.DisplayName, MinusOff - NameOff - 2), Value, bg);

        DrawStepButton(_boxX + MinusOff, y, "[-]", _staged[i] > 0, bg);
        string q = $"{_staged[i]}";
        _terminal.Text(_boxX + QtyOff + 1 - q.Length / 2, y, q, _staged[i] > 0 ? Title : Value, bg);
        DrawStepButton(_boxX + PlusOff, y, "[+]", CanIncrement(i), bg);

        if (_mode == TradeMode.Sell)
        {
            _terminal.Text(_boxX + OwnedOff, y, $"{Have(offer)}", Label, bg);
            // The share of its worth they pay: all of it for a thing wholly of what they buy, less
            // for one partly of other stuff. Gold when whole, grey when part.
            string share = TradeMaterials.ShareLabel(offer.Share);
            _terminal.Text(_boxX + ShareOff, y, Truncate(share, BoxW - 2 - ShareOff), offer.Share >= 1 ? Accept : Label, bg);
        }
    }

    /// <summary>
    /// What the trader deals in, under the title: buying, the shelf they sell from; selling, the
    /// materials they buy things of, and that a thing only partly of them fetches less.
    /// </summary>
    private string Dealing()
    {
        if (_mode == TradeMode.Buy)
            return _npc.SellTag is { } tag ? $"sells {tag.Label()}" : "sells nothing";
        if (_buying == null) return "buys nothing";
        return $"buys anything of {TradeMaterials.Join(_buying.Materials, "or")}, less for what is partly so";
    }

    /// <summary>
    /// Selling, with the pointer on a basket line: what the thing is made of and what of it the trader
    /// wants — the reason for its share — in the message row, which is otherwise empty.
    /// </summary>
    private string? HoveredSellHint()
    {
        if (_mode != TradeMode.Sell || _buying == null || BasketLineAt(_hoverMouseY) is not int i) return null;
        if (_hoverMouseX <= _boxX || _hoverMouseX >= _boxX + BoxW - 1) return null;
        var offer = Offers[i];
        var made  = TradeMaterials.UnitsOf(offer.Prototype, offer.VesselPrototype).Keys.ToList();
        var want  = _buying.WantedIn(offer.Prototype, offer.VesselPrototype);
        string own = _buying.IsOwnLine(offer.Prototype) ? "; from their own shelf, at half" : "";
        if (offer.Share >= 1)
            return $"{offer.DisplayName}: {TradeMaterials.Join(made)}, all of it wanted{own}";
        return $"{offer.DisplayName}: {TradeMaterials.Join(made)}; they want the {TradeMaterials.Join(want)}, "
             + $"{TradeMaterials.ShareLabel(offer.Share)} of its worth{own}";
    }

    private void RenderBasketPager(int y)
    {
        const string prev = "◂ prev", next = "next ▸";
        string mid = $"  goods {_basketPage + 1}/{BasketPages}  ";
        int total = prev.Length + mid.Length + next.Length;
        int x = _boxX + (BoxW - total) / 2;
        _basketPagerRow = y;
        _bPrevX0 = x; _bPrevX1 = x + prev.Length;
        _bNextX0 = _bPrevX1 + mid.Length; _bNextX1 = _bNextX0 + next.Length;
        bool canPrev = _basketPage > 0, canNext = _basketPage < BasketPages - 1;
        bool hp = canPrev && _hoverMouseY == y && _hoverMouseX >= _bPrevX0 && _hoverMouseX < _bPrevX1;
        bool hn = canNext && _hoverMouseY == y && _hoverMouseX >= _bNextX0 && _hoverMouseX < _bNextX1;
        _terminal.Text(_bPrevX0, y, prev, canPrev ? (hp ? BtnHovFg : BtnFg) : Disabled, hp ? BtnHovBg : Bg);
        _terminal.Text(_bPrevX1, y, mid, Label, Bg);
        _terminal.Text(_bNextX0, y, next, canNext ? (hn ? BtnHovFg : BtnFg) : Disabled, hn ? BtnHovBg : Bg);
    }

    private void RenderCoinCell(CoinCell cell, int x, int y)
    {
        if (cell.Coin == -2) return;   // the blank between two coinages
        if (cell.IsHeader)
        {
            bool local = cell.System == _local;
            string name = cell.System.Name + (cell.Continued ? " (cont.)" : "");
            string tag  = local ? "" : " · foreign";
            _terminal.Text(x, y, Truncate(name, ColW - tag.Length), local ? Value : Label, Bg);
            if (tag.Length > 0) _terminal.Text(x + Math.Min(name.Length, ColW - tag.Length), y, tag, Faint, Bg);
            return;
        }

        int c = cell.Coin;
        var coin = _coins[c];
        _coinRows.Add((c, x, y));
        int max = MaxOf(c);
        bool rowHov = _hoverMouseY == y && _hoverMouseX >= x + CMinus && _hoverMouseX < x + CPlus + 3;
        Vector4 bg = rowHov ? RowHovBg : Bg;
        _terminal.FillRect(x - 1, y, ColW + 1, 1, ' ', Value, bg);

        bool dead = max == 0;
        _terminal.SetCell(x + CGlyph, y, coin.Glyph, dead ? Disabled : coin.Color, bg);
        _terminal.Text(x + CName, y, Truncate(coin.Name, CNameW), dead ? Disabled : Value, bg);
        if (_mode == TradeMode.Buy)
        {
            string held = $"{_party.Get(coin)}";
            _terminal.Text(x + CHeld + 3 - held.Length, y, held, Faint, bg);
        }

        DrawStepButton(x + CMinus, y, "[-]", _offered[c] > 0, bg);
        int filled = max <= 0 ? 0 : (int)Math.Round(_offered[c] * (double)BarW / max);
        if (_offered[c] > 0) filled = Math.Max(1, filled);
        bool barHov = _hoverMouseY == y && _hoverMouseX >= x + CBar && _hoverMouseX < x + CBar + BarW && !dead;
        for (int k = 0; k < BarW; k++)
        {
            bool on = k < filled;
            bool under = barHov && k == _hoverMouseX - x - CBar;
            Vector4 fg = dead ? Faint : on ? coin.Color : BarEmpty;
            _terminal.SetCell(x + CBar + k, y, on ? '▰' : '▱', under ? StepHovFg : fg, under ? StepHovBg : bg);
        }
        DrawStepButton(x + CPlus, y, "[+]", _offered[c] < max, bg);
        string n = $"{_offered[c]}";
        _terminal.Text(x + CCount + 3 - n.Length, y, n, _offered[c] > 0 ? Title : dead ? Disabled : Value, bg);
    }

    private void RenderPager(int y, int count)
    {
        const string prev = "◂ prev", next = "next ▸";
        string mid = $"  coins {_page + 1}/{count}  ";
        int total = prev.Length + mid.Length + next.Length;
        int x = _boxX + (BoxW - total) / 2;
        _pagerRow = y;
        _prevX0 = x; _prevX1 = x + prev.Length;
        _nextX0 = _prevX1 + mid.Length; _nextX1 = _nextX0 + next.Length;
        _pageCount = count;
        bool canPrev = _page > 0, canNext = _page < count - 1;
        bool hp = canPrev && _hoverMouseY == y && _hoverMouseX >= _prevX0 && _hoverMouseX < _prevX1;
        bool hn = canNext && _hoverMouseY == y && _hoverMouseX >= _nextX0 && _hoverMouseX < _nextX1;
        _terminal.Text(_prevX0, y, prev, canPrev ? (hp ? BtnHovFg : BtnFg) : Disabled, hp ? BtnHovBg : Bg);
        _terminal.Text(_prevX1, y, mid, Label, Bg);
        _terminal.Text(_nextX0, y, next, canNext ? (hn ? BtnHovFg : BtnFg) : Disabled, hn ? BtnHovBg : Bg);
    }

    /// <summary>
    /// The vague scale: every word of it in a row, the one that fits the exchange lit — gold where the
    /// trader would take it, purple where they would not. Nothing in the basket lights nothing.
    /// </summary>
    private void RenderScale(int y)
    {
        string head = _mode == TradeMode.Buy ? "Offer: " : "Asking: ";
        const string gap = "  ";
        var words = Scale.Select(s => s.Word).ToArray();
        int len = head.Length + words.Sum(w => w.Length + 2) + gap.Length * (words.Length - 1);
        int x = _boxX + (BoxW - len) / 2;
        _terminal.Text(x, y, head, Label, Bg);
        x += head.Length;
        int? lit = ScaleIndex();
        bool ok = Acceptable;
        for (int i = 0; i < words.Length; i++)
        {
            bool on = lit == i;
            Vector4 fg = on ? (ok ? Accept : Refuse) : Faint;
            Vector4 bg = on ? (ok ? AcceptBg : RefuseBg) : Bg;
            _terminal.Text(x, y, $" {words[i]} ", fg, bg);
            x += words[i].Length + 2 + (i < words.Length - 1 ? gap.Length : 0);
        }
    }

    private void DrawButtons(int y, bool withConfirm)
    {
        const string leaveLabel = "[ Leave ]";
        _buttonsRow = y;

        if (!withConfirm)
        {
            _leaveX0 = _boxX + (BoxW - leaveLabel.Length) / 2;
            _leaveX1 = _leaveX0 + leaveLabel.Length;
            _confirmX0 = _confirmX1 = int.MinValue;
            bool h = _hoverMouseY == y && _hoverMouseX >= _leaveX0 && _hoverMouseX < _leaveX1;
            _terminal.Text(_leaveX0, y, leaveLabel, h ? BtnHovFg : BtnFg, h ? BtnHovBg : BtnBg);
            return;
        }

        // Overpaying is allowed and the excess is lost, so the button says so when it would be.
        bool overpaying = _mode == TradeMode.Buy && Acceptable && OfferWorth > Price;
        string confirmLabel = _mode == TradeMode.Buy
            ? (overpaying ? "[ Pay, keep no change ]" : "[ Confirm purchase ]")
            : "[ Confirm sale ]";
        int total = leaveLabel.Length + ButtonGap + confirmLabel.Length;
        int x = _boxX + (BoxW - total) / 2;

        _leaveX0 = x; _leaveX1 = x + leaveLabel.Length;
        bool hovLeave = _hoverMouseY == y && _hoverMouseX >= _leaveX0 && _hoverMouseX < _leaveX1;
        _terminal.Text(_leaveX0, y, leaveLabel, hovLeave ? BtnHovFg : BtnFg, hovLeave ? BtnHovBg : BtnBg);

        bool enabled = CanConfirm();
        _confirmX0 = _leaveX1 + ButtonGap; _confirmX1 = _confirmX0 + confirmLabel.Length;
        bool hovOk = enabled && _hoverMouseY == y && _hoverMouseX >= _confirmX0 && _hoverMouseX < _confirmX1;
        Vector4 fg = enabled ? OkFg : Disabled;
        Vector4 bg = enabled ? (hovOk ? OkHovBg : OkBg) : Bg;
        _terminal.Text(_confirmX0, y, confirmLabel, fg, bg);
    }

    /// <summary>Whether the cursor's column is on the three-cell step button starting at <paramref name="x"/>.</summary>
    private bool OverStepButton(int x) => _hoverMouseX >= x && _hoverMouseX < x + 3;

    private void DrawStepButton(int x, int y, string label, bool enabled, Vector4 rowBg)
    {
        bool hov = enabled && _hoverMouseY == y && OverStepButton(x);
        Vector4 fg = enabled ? (hov ? StepHovFg : Value) : Disabled;
        Vector4 bg = hov ? StepHovBg : rowBg;
        _terminal.Text(x, y, label, fg, bg);
    }

    private static string Truncate(string s, int max) =>
        s.Length <= max ? s : (max <= 1 ? s.Substring(0, Math.Max(0, max)) : s.Substring(0, max - 1) + "…");

    /// <summary>
    /// Delivers one unit of an offer. For a bundle the vessel is filled before it is handed over,
    /// so the liquid never has to find a home on its own — placing the bottle first and pouring
    /// afterwards would fail whenever the buyer owns no other vessel.
    /// </summary>
    private bool BuyOne(TradeOffer offer)
    {
        if (offer.VesselPrototype is null)
            return _member.AcquireItem(ItemRegistry.NewInstance(offer.Prototype));

        var vessel = ItemRegistry.NewInstance(offer.VesselPrototype);
        var liquid = ItemRegistry.NewInstance(offer.Prototype);

        if (vessel is not IContainer container || !container.TryAdd(liquid)) return false;
        return _member.AcquireItem(vessel);
    }

    // ═══════════════════════════════════════════════════════════════
    // Box widgets
    // ═══════════════════════════════════════════════════════════════

    /// <summary>Fills and frames the centered box; <paramref name="innerRows"/> excludes the borders.</summary>
    private void DrawBox(int innerRows)
    {
        _boxH = innerRows + 2;
        _boxX = Math.Max(0, (_terminal.Width  - BoxW)  / 2);
        _boxY = Math.Max(0, (_terminal.Height - _boxH) / 2);

        _terminal.FillRect(_boxX, _boxY, BoxW, _boxH, ' ', Value, Bg);

        int x1 = _boxX + BoxW - 1, y1 = _boxY + _boxH - 1;
        for (int x = _boxX; x <= x1; x++)
        {
            _terminal.SetCell(x, _boxY, '─', Border, Bg);
            _terminal.SetCell(x, y1,    '─', Border, Bg);
        }
        for (int y = _boxY; y <= y1; y++)
        {
            _terminal.SetCell(_boxX, y, '│', Border, Bg);
            _terminal.SetCell(x1,    y, '│', Border, Bg);
        }
        _terminal.SetCell(_boxX, _boxY, '┌', Border, Bg);
        _terminal.SetCell(x1,    _boxY, '┐', Border, Bg);
        _terminal.SetCell(_boxX, y1,    '└', Border, Bg);
        _terminal.SetCell(x1,    y1,    '┘', Border, Bg);
    }

    /// <summary>Section rule with one blank row of breathing room either side; advances <paramref name="y"/> past all three.</summary>
    private void DrawSectionBreak(ref int y, string? caption = null)
    {
        y++;                        // blank above
        DrawSeparator(y++, caption);
        y++;                        // blank below
    }

    /// <summary>Horizontal rule across the box, optionally with a centered caption.</summary>
    private void DrawSeparator(int y, string? caption = null)
    {
        for (int x = _boxX + 1; x < _boxX + BoxW - 1; x++)
            _terminal.SetCell(x, y, '─', Sep, Bg);
        _terminal.SetCell(_boxX, y,            '├', Border, Bg);
        _terminal.SetCell(_boxX + BoxW - 1, y, '┤', Border, Bg);
        if (caption != null)
            CenteredInBox(y, $" {caption} ", Label, Bg);
    }

    private void CenteredInBox(int y, string text, Vector4 fg, Vector4 bg)
    {
        if (text.Length == 0) return;
        int x = _boxX + (BoxW - text.Length) / 2;
        _terminal.Text(x, y, text, fg, bg);
    }

    // ═══════════════════════════════════════════════════════════════
    // Virtual inventory — mirrors PartyMember.TryAcquireItem placement priority
    // (preferred anchor → any compatible anchor → equipped container) against a
    // snapshot of free capacity, so multiple staged buys are validated together.
    // ═══════════════════════════════════════════════════════════════
    private sealed class VirtualInventory
    {
        private readonly Dictionary<EquipmentAnchor, int> _anchorFree = new();
        private readonly List<(IContainer c, int free)> _containers = new();
        private readonly PartyMember _member;

        // Deliberately no weight budget: buying is an acquisition like any other, and weight does
        // not gate acquisition — it gates travel. Overspending on heavy goods is allowed, and the
        // consequence is discovered at the travel panel, not at the merchant's stall.
        public VirtualInventory(PartyMember m)
        {
            _member = m;
            foreach (EquipmentAnchor a in Enum.GetValues<EquipmentAnchor>())
                _anchorFree[a] = m.AvailableSlots(a);

            foreach (var it in m.GetAllItems())
                if (it is IContainer c)
                    _containers.Add((c, c.AvailableSlots));
        }

        /// <summary>
        /// Places a whole catalogue line. For a bundle the vessel must be placed first and then
        /// registered as available space, because the liquid's only home is the bottle arriving
        /// alongside it — checking the liquid against the player's existing vessels would wrongly
        /// reject a bundle bought by someone carrying nothing.
        /// </summary>
        public bool TryPlaceOffer(TradeOffer offer)
        {
            if (offer.VesselPrototype is null) return TryPlace(offer.Prototype);

            if (!TryPlace(offer.VesselPrototype)) return false;
            if (offer.VesselPrototype is IContainer vessel) AddPendingVessel(vessel);
            return TryPlaceLiquid(offer.Prototype);
        }

        public bool TryPlace(Item item)
        {
            int need = item.SlotCount;
            if (item.IsLiquid) return TryPlaceLiquid(item);

            if (item.PreferredAnchor is { } pref
                && _member.CanPlace(pref, item) && _anchorFree[pref] >= need)
            {
                _anchorFree[pref] -= need;
                return true;
            }

            foreach (EquipmentAnchor a in Enum.GetValues<EquipmentAnchor>())
                if (_member.CanPlace(a, item) && _anchorFree[a] >= need)
                {
                    _anchorFree[a] -= need;
                    return true;
                }

            for (int i = 0; i < _containers.Count; i++)
            {
                var (c, free) = _containers[i];
                if (c.CanContain(item) && free >= need)
                {
                    _containers[i] = (c, free - need);
                    return true;
                }
            }

            return false;
        }

        /// <summary>A liquid only ever goes into a vessel — no anchor will take it.</summary>
        private bool TryPlaceLiquid(Item liquid)
        {
            int need = liquid.SlotCount;

            for (int i = 0; i < _containers.Count; i++)
            {
                var (c, free) = _containers[i];
                if (c.Kind == ContainerKind.Vessel && c.CanContain(liquid) && free >= need)
                {
                    _containers[i] = (c, free - need);
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Registers a vessel the player does not own yet but is buying in the same transaction, so
        /// a bundle's liquid can be placed into the bottle that arrives with it.
        /// </summary>
        public void AddPendingVessel(IContainer vessel) => _containers.Add((vessel, vessel.ContentSlots));
    }
}
