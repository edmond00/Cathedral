// MapTreeOverlay.Swap.cs — playing another member, shown: the tree of the member played goes back
// into its base, their glyph walks from the base out to their token on the card's name row, then the
// glyph of the member taken up walks from their token to the middle of their card, and the tree there
// grows from it. Presentation only: the controller switches once it is over (SwapDone).

#nullable enable
using System;
using System.Linq;
using OpenTK.Mathematics;
using Cathedral.Game.Narrative;

namespace Cathedral.Game;

/// <summary>A switch of member being shown: from the member played to the one clicked.</summary>
public sealed class MemberSwap
{
    public required PartyMember From { get; init; }
    public required PartyMember To { get; init; }
    public readonly long Created = Environment.TickCount64;
    /// <summary>When the glyphs set out: once the tree has gone back in, or waited for long enough.</summary>
    public long? MoveStart;
}

public sealed partial class MapTreeOverlay
{
    /// <summary>A switch of member being shown, or null. Set by the controller, cleared by it once <see cref="SwapDone"/>.</summary>
    public MemberSwap? Swap { get; set; }

    /// <summary>Whether the switch shown has finished: the member taken up stands in the middle of their card.</summary>
    public bool SwapDone { get; private set; }

    // The member whose token is not drawn on the name row this frame: their glyph is the one moving.
    private PartyMember? _swapHidden;
    private (int X, int Y)? _swapCell;
    private Vector4 _swapInk;
    private (int X, int Y)? _swapLastCell;

    /// <summary>Milliseconds a cell of the glyph's way, and the least and most a leg may take.</summary>
    private const double SwapStepMs = 45, SwapLegMinMs = 260, SwapLegMaxMs = 900;
    /// <summary>The pause between the two legs, and after the second before the tree grows.</summary>
    private const double SwapPauseMs = 120, SwapDwellMs = 180;
    /// <summary>The longest the glyphs wait for the tree to go back in.</summary>
    private const double SwapWitherWaitMs = 2500;

    /// <summary>
    /// Works out, before anything is painted, which token is hidden and where the moving glyph stands
    /// this frame: the tokens are drawn by every card, the glyph after them.
    /// </summary>
    private void PlanSwap(LocationMap.MapCanvas canvas)
    {
        _swapHidden = null;
        _swapCell = null;
        if (Swap is not { } s) { SwapDone = false; _swapLastCell = null; return; }

        var fromCard = Frame.Cards.FirstOrDefault(c => c.Tokens.Any(t => ReferenceEquals(t, s.From)));
        var toCard   = Frame.Cards.FirstOrDefault(c => c.Tokens.Any(t => ReferenceEquals(t, s.To)));
        if (fromCard == null || toCard == null || canvas.CardOf(fromCard.Area) is not { } fa || canvas.CardOf(toCard.Area) is not { } ta)
        {
            SwapDone = true;
            return;
        }
        var fromCentre = Centre(canvas, fa);
        var toCentre   = Centre(canvas, ta);
        var fromSlot   = Slot(canvas, fromCard, fa, s.From);
        var toSlot     = Slot(canvas, toCard, ta, s.To);

        long now = Environment.TickCount64;
        // The tree goes back in first, the member played standing at its base meanwhile.
        if (s.MoveStart == null)
        {
            if (Withering && now - s.Created < SwapWitherWaitMs)
            {
                _swapHidden = s.From;
                _swapCell = fromCentre;
                _swapInk = Config.Colors.BrightYellow;
                return;
            }
            s.MoveStart = now;
        }

        double t = now - s.MoveStart.Value;
        double leg1 = LegMs(fromCentre, fromSlot), leg2 = LegMs(toSlot, toCentre);
        if (t < leg1)
        {
            // The member played goes out to their place on the name row, and is no longer the one played.
            double k = t / leg1;
            _swapHidden = s.From;
            _swapCell = Along(fromCentre, fromSlot, k);
            _swapInk = Vector4.Lerp(Config.Colors.BrightYellow, Config.Colors.Ochre, (float)k);
        }
        else if (t < leg1 + SwapPauseMs)
        {
            // Back on the name row as a token among the others; the next leg has not begun.
        }
        else
        {
            // The member taken up comes from their token to the middle of their card.
            double k = Math.Min(1, (t - leg1 - SwapPauseMs) / leg2);
            _swapHidden = s.To;
            _swapCell = Along(toSlot, toCentre, k);
            _swapInk = Vector4.Lerp(Config.Colors.Ochre, Config.Colors.BrightYellow, (float)k);
            if (t >= leg1 + SwapPauseMs + leg2 + SwapDwellMs) SwapDone = true;
        }
    }

    /// <summary>Draws the moving glyph, over the map and the tree going back in, with a tick for each cell it enters.</summary>
    private void PaintSwap(LocationMap.MapCanvas canvas)
    {
        if (_swapCell is not { } cell) return;
        canvas.Put(cell.X, cell.Y, Config.GlyphSphere.ProtagonistChar, _swapInk);
        _keepTint.Add(cell);
        _lit.Add(cell);
        if (_swapLastCell != null && _swapLastCell != cell) _freshHalves++;
        _swapLastCell = cell;
    }

    private static (int X, int Y) Centre(LocationMap.MapCanvas canvas, (int X, int Y) at)
        => (at.X + canvas.CardWidth / 2, at.Y + canvas.CardHeight / 2);

    /// <summary>Where <paramref name="member"/>'s token stands on the name row, as <c>PaintCardMarks</c> lays them.</summary>
    private static (int X, int Y) Slot(LocationMap.MapCanvas canvas, CardFrame card, (int X, int Y) at, PartyMember member)
    {
        int i = card.Tokens.FindIndex(t => ReferenceEquals(t, member));
        return (at.X + canvas.CardWidth - 1 - card.Tokens.Count + i, at.Y + canvas.CardNameRow);
    }

    private static double LegMs((int X, int Y) a, (int X, int Y) b)
        => Math.Clamp(Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y)) * SwapStepMs, SwapLegMinMs, SwapLegMaxMs);

    /// <summary>The cell a fraction <paramref name="k"/> of the way from <paramref name="a"/> to <paramref name="b"/>, eased in and out.</summary>
    private static (int X, int Y) Along((int X, int Y) a, (int X, int Y) b, double k)
    {
        double e = k * k * (3 - 2 * k);
        return ((int)Math.Round(a.X + (b.X - a.X) * e), (int)Math.Round(a.Y + (b.Y - a.Y) * e));
    }
}
