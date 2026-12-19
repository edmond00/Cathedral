using System;
using OpenTK.Mathematics;
using Cathedral.Terminal;
using Cathedral.Terminal.Utils;
using Cathedral.Game.AreaArt;
using Cathedral.Game.Narrative;

namespace Cathedral.Game.Creation;

/// <summary>The two steps of the creation screen, in order.</summary>
public enum CreationStep { Anatomy, Portrait }

/// <summary>
/// Renders the protagonist creation screen, in two steps.
///
/// <para><b>Anatomy</b>: body art on the left with interactive organ-part highlighting, stats panel on
/// the right with score bars. Left-click art cells to raise an organ part, the arrows to raise or
/// lower it. The points come from the species' five pools (<see cref="People.Pools"/>), one per
/// region of the body, every point of every organ, the first one too: a region's header says what its
/// pool has left, and a raise is refused when it has nothing left, whatever the others hold. The body
/// opens on <see cref="Protagonist.OpenBody"/>. The species is named at the top.</para>
///
/// <para>Its footer has RANDOM, which deals every point still left at random (or, when none is
/// left, deals the whole body again), and BACK, which leaves creation for the peoples box it was
/// entered from (<see cref="OnBack"/>).</para>
///
/// <para><b>Portrait</b>: the face (<see cref="PortraitPictures"/>) and the name, with NEW NAME and
/// NEW PORTRAIT, and BACK to the anatomy step beside CONTINUE. The name is drawn in the species' way
/// and for the sex the genitories set on the step before.</para>
///
/// Delegates body art rendering and hover logic to BodyArtViewer,
/// adding score editing controls and the continue button on top.
/// </summary>
public class ProtagonistCreationRenderer
{
    private readonly TerminalHUD _terminal;
    private readonly BodyArtViewer _viewer;
    private readonly Protagonist _protagonist;

    // Footer layout: the anatomy step's buttons stand in the footer, RANDOM over BACK and CONTINUE;
    // the portrait step's under its two buttons, BACK and CONTINUE the second pair of the group.
    private const string ContinueLabel = "[ CONTINUE ]";
    private const string BackLabel = "[ BACK ]";
    private const string RandomLabel = "[ RANDOM ]";
    private int ContinueButtonW => Step == CreationStep.Portrait ? ContinueLabel.Length : ContinueLabel.Length + 2;
    private int ContinueButtonX => Step == CreationStep.Portrait ? 50 + 2 : 84;
    private int ContinueButtonY => Step == CreationStep.Portrait ? ButtonsRowP + 2 : NavRowA;
    private int BackButtonX => Step == CreationStep.Portrait ? 50 - 2 - BackLabel.Length : BodyArtViewer.PanelContentX;
    private int BackButtonY => ContinueButtonY;

    // The anatomy footer's rows: the rule, the points left, RANDOM, then BACK and CONTINUE.
    private const int FooterRuleRow = 91;
    private const int PointsRow = 93;
    private const int RandomRow = 95;
    private const int NavRowA = 97;
    private static int RandomX => BodyArtViewer.PanelContentX;

    // The species banner (top of the body-art pane).
    private const int BannerRow = 2;
    private const int BannerX = 2;

    // The portrait step's layout: the face centred over the name and the two buttons.
    private const int PortraitX = (100 - PortraitPictures.CellsW) / 2;
    private const int PortraitY = 12;
    private const int NameRowP = PortraitY + PortraitPictures.CellsH + 3;
    private const int ButtonsRowP = NameRowP + 5;
    private const string NewNameLabel = "[ NEW NAME ]";
    private const string NewPortraitLabel = "[ NEW PORTRAIT ]";
    private static int NewNameX => 50 - 2 - NewNameLabel.Length;
    private static int NewPortraitX => 50 + 2;

    // State
    private bool _continueHovered;
    private string? _hovered;        // the portrait step's hovered button
    private bool _portraitShown;     // whether the face was drawn on the last render
    private int _shownVersion = -1;  // which picture of it (a frame of its making, or the face)

    /// <summary>Which step is up.</summary>
    public CreationStep Step { get; private set; } = CreationStep.Anatomy;

    /// <summary>Callback for when the player clicks Continue.</summary>
    public Action? OnContinue { get; set; }

    /// <summary>Callback for BACK on the anatomy step: creation is left for the screen before it.</summary>
    public Action? OnBack { get; set; }

    /// <summary>Cell position of the Continue button, so --cli can press it by name.</summary>
    public (int X, int Y) CliContinueButton => (ContinueButtonX, ContinueButtonY);

    public ProtagonistCreationRenderer(TerminalHUD terminal, Protagonist protagonist, BodyArtData artData)
    {
        _terminal = terminal ?? throw new ArgumentNullException(nameof(terminal));
        _protagonist = protagonist ?? throw new ArgumentNullException(nameof(protagonist));

        _viewer = new BodyArtViewer(terminal, protagonist, artData)
        {
            StatsStartRow = 6,
            ShowScoreEditControls = true,
            ShowClickHints = true,
            ShowVessels = true,
            RegionPools = protagonist.People?.Pools,
        };
        _viewer.ComputeLayout();
    }

    /// <summary>Full render of the creation screen.</summary>
    public void Render()
    {
        _terminal.Fill(' ', Config.Colors.Black, Config.Colors.Black);
        _terminal.Visible = true;

        if (Step == CreationStep.Portrait) { RenderPortraitStep(); return; }

        _viewer.RenderBodyArt();
        RenderSpeciesBanner();
        RenderPanelHeader();
        int lastRow = _viewer.RenderOrganStats();
        int descRow = _viewer.RenderHoveredOrganDescription(lastRow);
        _viewer.RenderHoveredDetail(descRow);
        _viewer.RenderHoveredRegionDetail(lastRow);
        RenderFooter();

        // Edge rules against the sphere, drawn last so nothing overwrites them
        _terminal.DrawSideRails();
    }

    /// <summary>Whether the heart drawn on the organ step began a beat since the last ask (its sound is the caller's).</summary>
    public bool TakeHeartbeat() => Step == CreationStep.Anatomy && _viewer.TakeHeartbeat();

    /// <summary>Called every frame. Handles blink animation for hovered organ part.</summary>
    public void Update()
    {
        if (Step == CreationStep.Portrait)
        {
            // The face is drawn off the frame; once it is ready it is put on screen.
            // asked every frame, done or not: a face no screen asks for is forgotten (PortraitPictures.Sweep)
            if (PortraitPictures.Show(_protagonist) is var face && !_portraitShown && face.Version != _shownVersion) Render();
            return;
        }
        _viewer.AnimateVessels();
        if (_viewer.UpdateBlink())
        {
            // RenderBodyArt repaints (and clears) the whole left pane, so the species banner must be
            // redrawn on top of it or it would vanish on blink frames.
            _viewer.RenderBodyArt();
            RenderSpeciesBanner();
            // The left pane repaint reaches column 0, so the rails go back on top of it
            _terminal.DrawSideRails();
        }
    }

    /// <summary>Handle mouse hover at terminal coordinates.</summary>
    public void OnMouseMove(int x, int y)
    {
        if (Step == CreationStep.Portrait)
        {
            string? now = PortraitButtonAt(x, y);
            bool cont = IsOnContinueButton(x, y);
            if (now != _hovered || cont != _continueHovered)
            {
                _hovered = now;
                _continueHovered = cont;
                Render();
            }
            return;
        }
        bool viewerChanged = _viewer.ProcessHover(x, y);
        bool newContinueHovered = IsOnContinueButton(x, y);
        string? newHovered = FooterButtonAt(x, y);
        bool buttonsChanged = newContinueHovered != _continueHovered || newHovered != _hovered;

        if (viewerChanged || buttonsChanged)
        {
            _continueHovered = newContinueHovered;
            _hovered = newHovered;
            Render();
        }
    }

    /// <summary>Handle left click at terminal coordinates (+1 to organ part score).</summary>
    public void OnMouseClick(int x, int y)
    {
        if (Step == CreationStep.Portrait)
        {
            switch (PortraitButtonAt(x, y))
            {
                case "new-name":     _protagonist.RegenerateName(); Render(); return;
                case "new-portrait": _protagonist.RegeneratePortrait(); _portraitShown = false; _shownVersion = -1; Render(); return;
                case "back":
                    // Back to the organs, as they were left: nothing on this step is undone.
                    Step = CreationStep.Anatomy;
                    _hovered = null;
                    _continueHovered = false;
                    Render();
                    return;
            }
            if (IsOnContinueButton(x, y)) OnContinue?.Invoke();
            return;
        }

        if (IsOnContinueButton(x, y))
        {
            // On to the face and the name, drawn for the sex just set.
            Step = CreationStep.Portrait;
            _continueHovered = false;
            PortraitPictures.Show(_protagonist);
            Render();
            return;
        }

        // A gender change (genitories score crossing 0) rerolls the name to match the new sex.
        bool maleBefore = IsMale();

        switch (FooterButtonAt(x, y))
        {
            case "back":
                _hovered = null;
                OnBack?.Invoke();
                return;
            case "random":
                // What is left is dealt; with nothing left, the whole body is dealt again.
                if (_viewer.GetRemainingPoints() <= 0) _protagonist.OpenBody();
                _viewer.FillRandomly(GameRng.Stream("creation-random"));
                RegenerateIfGenderChanged(maleBefore);
                Render();
                return;
        }

        // Check arrow buttons in stats panel
        int arrowDelta = _viewer.GetArrowClickDelta(x, y);
        if (arrowDelta != 0)
        {
            var partId = _viewer.GetOrganPartIdAtRow(y);
            if (partId != null)
            {
                _viewer.AdjustOrganPartScore(partId, arrowDelta);
                RegenerateIfGenderChanged(maleBefore);
                Render();
                return;
            }
        }

        var clickedPart = _viewer.GetOrganPartAtPosition(x, y);
        if (clickedPart != null)
        {
            _viewer.CycleOrganPartScore(clickedPart);
            RegenerateIfGenderChanged(maleBefore);
            Render();
        }
    }

    /// <summary>True when the protagonist's current genitories score reads as male (&gt; 0).</summary>
    private bool IsMale() => (_protagonist.GetOrganPartById("genitories")?.Score ?? 1) > 0;

    /// <summary>Rerolls the name when the last score edit flipped the gender.</summary>
    private void RegenerateIfGenderChanged(bool maleBefore)
    {
        if (IsMale() != maleBefore)
            _protagonist.RegenerateName();
    }

    /// <summary>Right click has no effect in creation mode.</summary>
    public void OnRightClick(int x, int y) { }

    // ── Panel header ─────────────────────────────────────────────

    /// <summary>Names the species chosen over the sky at the top of the body-art pane.</summary>
    private void RenderSpeciesBanner()
    {
        if (_protagonist.People is not { } p) return;
        _terminal.Text(BannerX, BannerRow, "one of the", Config.Colors.DarkYellowGrey, Config.Colors.Black);
        _terminal.Text(BannerX + 11, BannerRow, p.Name.ToUpperInvariant(), Config.Colors.BrightYellow, Config.Colors.Black);
    }

    // ── The portrait step ────────────────────────────────────────

    private void RenderPortraitStep()
    {
        _terminal.CenteredText(3, "P R O T A G O N I S T", Config.Colors.BrightYellow, Config.Colors.Black);
        _terminal.CenteredText(5, "A FACE AND A NAME", Config.Colors.DarkYellowGrey, Config.Colors.Black);

        // The frame round the face.
        _terminal.DrawBox(PortraitX - 1, PortraitY - 1, PortraitPictures.CellsW + 2, PortraitPictures.CellsH + 2,
            BoxStyle.Single, Config.Colors.DarkYellowGrey, Config.Colors.Black);

        _terminal.CenteredText(NameRowP, _protagonist.DisplayName, Config.Colors.BrightYellow, Config.Colors.Black);
        bool male = Cathedral.Game.Npc.NpcLabelResolver.GenderIsMale(_protagonist);
        int days = (int)_protagonist.GetAgeDays();
        string who = $"{(male ? "a boy" : "a girl")} of the {_protagonist.People?.Name ?? "people"}, {days} days old";
        _terminal.CenteredText(NameRowP + 2, who, Config.Colors.MediumGray60, Config.Colors.Black);

        Button(NewNameX, ButtonsRowP, NewNameLabel, _hovered == "new-name");
        Button(NewPortraitX, ButtonsRowP, NewPortraitLabel, _hovered == "new-portrait");
        Button(BackButtonX, BackButtonY, BackLabel, _hovered == "back");

        RenderContinue();
        _terminal.DrawSideRails();

        // The face last: the half cells show only through cells nothing has written since.
        // Until it is done, the latest frame of its making; Update redraws on each new one.
        var face = PortraitPictures.Show(_protagonist);
        _portraitShown = face.Done;
        _shownVersion = face.Version;
        var art = face.Art;
        if (art != null) PictureCells.DrawHalves(_terminal, art, PortraitX, PortraitY, c => c);
        else _terminal.Text(PortraitX + 12, PortraitY + 19, "a face forms...", Config.Colors.DarkGray40, Config.Colors.Black);
    }

    private void Button(int x, int y, string label, bool hovered)
        => _terminal.Text(x, y, label,
            hovered ? Config.Colors.BrightYellow : Config.Colors.White,
            hovered ? Config.Colors.DarkYellow : Config.Colors.Black);

    private string? PortraitButtonAt(int x, int y)
        => IsOnBackButton(x, y) ? "back"
         : y != ButtonsRowP ? null
         : x >= NewNameX && x < NewNameX + NewNameLabel.Length ? "new-name"
         : x >= NewPortraitX && x < NewPortraitX + NewPortraitLabel.Length ? "new-portrait"
         : null;

    /// <summary>The anatomy step's BACK or RANDOM under the cell, or null.</summary>
    private string? FooterButtonAt(int x, int y)
        => Step != CreationStep.Anatomy ? null
         : IsOnBackButton(x, y) ? "back"
         : y == RandomRow && x >= RandomX && x < RandomX + RandomLabel.Length ? "random"
         : null;

    private bool IsOnBackButton(int x, int y)
        => y == BackButtonY && x >= BackButtonX && x < BackButtonX + BackLabel.Length;

    /// <summary>
    /// A button's cell, for the CLI: <c>back</c> on either step, <c>random</c> on the anatomy step,
    /// <c>name</c> and <c>portrait</c> on the portrait step; null where the step has no such button.
    /// </summary>
    public (int X, int Y)? CliButton(string which) => which switch
    {
        "back"                                           => (BackButtonX + 1, BackButtonY),
        "random"   when Step == CreationStep.Anatomy     => (RandomX + 1, RandomRow),
        "name"     when Step == CreationStep.Portrait    => (NewNameX + 1, ButtonsRowP),
        "portrait" when Step == CreationStep.Portrait    => (NewPortraitX + 1, ButtonsRowP),
        _ => null,
    };

    /// <summary>Whether the face is on screen (false while it is still being drawn).</summary>
    public bool CliPortraitShown => _portraitShown;

    private void RenderPanelHeader()
    {
        _terminal.Text(BodyArtViewer.PanelContentX, 1, "P R O T A G O N I S T", Config.Colors.BrightYellow, Config.Colors.Black);
        _terminal.Text(BodyArtViewer.PanelContentX, 2, "C R E A T I O N", Config.Colors.DarkYellowGrey, Config.Colors.Black);
        _terminal.Text(BodyArtViewer.PanelContentX, 4, "──────────────────────────────", Config.Colors.DarkGray35, Config.Colors.Black);
    }

    // ── Footer ───────────────────────────────────────────────────

    private void RenderFooter()
    {
        int remaining = _viewer.GetRemainingPoints();

        _terminal.Text(BodyArtViewer.PanelContentX, FooterRuleRow, "──────────────────────────────", Config.Colors.DarkGray35, Config.Colors.Black);
        Vector4 pointsColor = remaining > 0 ? Config.Colors.BrightYellow : Config.Colors.DarkGray35;
        int budget = _protagonist.People != null ? Peoples.TotalPoints : BodyArtViewer.PointBudget;
        string pointsText = _protagonist.People != null
            ? $"Points: {remaining}/{budget} left, by region"
            : $"Points: {remaining}/{budget} remaining";
        _terminal.Text(BodyArtViewer.PanelContentX, PointsRow, pointsText, pointsColor, Config.Colors.Black);
        Button(RandomX, RandomRow, RandomLabel, _hovered == "random");
        Button(BackButtonX, BackButtonY, BackLabel, _hovered == "back");
        RenderContinue();
    }

    private void RenderContinue()
    {
        Vector4 btnText, btnBg;
        if (_continueHovered)
        {
            btnText = Config.Colors.BrightYellow;
            btnBg = Config.Colors.DarkYellow;
        }
        else
        {
            btnText = Config.Colors.White;
            btnBg = Config.Colors.Black;
        }

        _terminal.FillRect(ContinueButtonX, ContinueButtonY, ContinueButtonW, 1, ' ', btnText, btnBg);
        int lblX = ContinueButtonX + (ContinueButtonW - ContinueLabel.Length) / 2;
        _terminal.Text(lblX, ContinueButtonY, ContinueLabel, btnText, btnBg);
    }

    // ── Helpers ──────────────────────────────────────────────────

    private bool IsOnContinueButton(int x, int y)
    {
        return y == ContinueButtonY && x >= ContinueButtonX && x < ContinueButtonX + ContinueButtonW;
    }

    /// <summary>Returns a stable element id for the UI element at (x, y), or null if none.</summary>
    public string? GetHoveredElementId(int x, int y)
    {
        if (IsOnContinueButton(x, y)) return "continue";
        if (Step == CreationStep.Portrait) return PortraitButtonAt(x, y);
        if (FooterButtonAt(x, y) is { } footer) return footer;
        int arrowDelta = _viewer.GetArrowClickDelta(x, y);
        if (arrowDelta != 0)
        {
            var partId = _viewer.GetOrganPartIdAtRow(y);
            return partId != null ? $"arrow:{partId}:{arrowDelta}" : null;
        }
        return _viewer.GetOrganPartAtPosition(x, y) is { } part ? $"organ:{part}" : null;
    }

    /// <summary>Returns true if the cell at (x, y) is a clickable/hoverable UI element.</summary>
    public bool IsInteractiveCell(int x, int y) => GetHoveredElementId(x, y) != null;
}
