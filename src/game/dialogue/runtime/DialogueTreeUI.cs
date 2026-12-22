using System;
using System.Collections.Generic;
using OpenTK.Mathematics;
using Cathedral.Game.Dialogue.Affinity;
using Cathedral.Game.Dialogue.Tree;
using Cathedral.Game.Narrative;
using Cathedral.Game.Narrative.Preview;
using Cathedral.Game.Npc;
using Cathedral.Terminal;
using Cathedral.Terminal.Utils;
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.Dialogue.Runtime;

/// <summary>
/// Renders a dialogue tree session onto the terminal HUD.
///
/// Visual structure:
///   Portraits   : a window over the narration's map, the speaker's face at its top left and the
///                 person spoken to at its top right (<see cref="PortraitPictures"/>), each framed,
///                 its name on the frame's foot. Whoever is not the one to act is in the dark: the
///                 speaker while the other talks, the other while the speaker chooses a reply, both
///                 while a mind writes (its box stands over the whole window) or the dice roll
///   Header row  : NPC name (left) | affinity label (centre) | affinity pips (right)
///   Separator
///   Scrollable log  : NPC speech, selectable player replies, system messages. What the person
///                     spoken to says is written straight into the log as it is said, in their
///                     voice, with the CONTINUE on the footer's row — never in a box. The replies are
///                     ordinary buffer lines (like narration action lines), so they scroll with
///                     the conversation; after a pick the chosen one stays highlighted and the
///                     rest grey out
///   Separator
///   Status bar  : speaker name (left) | beauty dice (centre) | attire dice (right)
///
/// Header and footer together account for the whole dice pool the branch-end check will roll —
/// affinity above, beauty and attire below — each drawn as the same pip bar, so the player can read
/// what they bring to the conversation without opening a menu. The footer gives way to the
/// generating message while the LLM is writing.
///
/// Coordinate system: all x/y values are terminal cell coordinates.
/// </summary>
public class DialogueTreeUI : TerminalPanelUI
{
    private readonly NpcEntity    _npc;
    private readonly PartyMember  _speaker;
    private readonly string       _partyMemberId;

    /// <summary>
    /// The narration session's shared text history — the conversation's own lines plus everything
    /// that came before it in this location visit, greyed out.
    /// </summary>
    private readonly NarrationScrollBuffer _buffer;

    /// <summary>Rows reserved at the bottom of the content area for the footer exit button.</summary>
    private const int FooterRows = 2;

    // ── The portraits' window, above the log ───────────────────────────────────
    // A box over the narration's map from row BandTop to BandBottom, holding two framed faces of
    // PortraitPictures.CellsW x CellsH cells; the panel proper (header, log, footer) starts under it.
    private const int BandTop     = 1;
    private const int FrameTop    = BandTop + 1;
    private const int FaceY       = FrameTop + 1;
    private const int FrameBottom = FaceY + PortraitPictures.CellsH;
    private const int BandBottom  = FrameBottom + 1;
    private const int FrameW      = PortraitPictures.CellsW + 2;
    private const int PcFrameX    = 3;
    private const int NpcFrameX   = 100 - 1 - 2 - FrameW;   // as far from the right edge as the speaker's from the left

    /// <summary>The paddings the panel is laid out with: the portraits' window takes the top.</summary>
    private const int PanelTop = BandBottom + 2, PanelBottom = 3, PanelSide = 1;

    /// <summary>How dark a face in the dark is drawn.</summary>
    private const float Shade = 0.22f;

    /// <summary>Who is in the light at the last render, for <c>inspect portraits</c>.</summary>
    private (bool Pc, bool Npc) _lit;
    private bool _pcShown, _npcShown, _inlineLine;

    // Row → option index mapping, rebuilt every Render call
    private readonly Dictionary<int, int> _optionRowToIndex = new();

    public DialogueTreeUI(
        TerminalHUD           terminal,
        NpcEntity             npc,
        PartyMember           speaker,
        NarrationScrollBuffer scrollBuffer)
        : base(terminal, PanelTop, PanelBottom, PanelSide, PanelSide)
    {
        _npc           = npc;
        _speaker       = speaker;
        _partyMemberId = speaker.AffinityKey;
        _buffer        = scrollBuffer;
    }

    /// <summary>The overlay boxes stand over the whole window, the portraits included.</summary>
    protected override (int Top, int Height) BoxArea => (BandTop, _layout.STATUS_BAR_Y - BandTop);

    // ── Public API ─────────────────────────────────────────────────────────────

    /// <summary>
    /// What a script reads of the portraits: who is in the light, whether each face is drawn yet, and
    /// whether a line is being said straight into the log.
    /// </summary>
    public bool CliFacesPending => !(_pcShown && _npcShown);

    public string CliPortraits =>
        $"portraits pc={(_lit.Pc ? "lit" : "dark")} npc={(_lit.Npc ? "lit" : "dark")} "
        + $"faces={(_pcShown && _npcShown ? "shown" : "pending")} npc-line={(_inlineLine ? "inline" : "none")}";

    /// <summary>
    /// What a script reads of the log as last drawn: its lines, the window it is shown in, where it is
    /// scrolled to and how far it can go, whether its last line is in sight, and how many of the live
    /// replies stand on a row a click reaches, and of how many the mind has spoken
    /// (<c>inspect dialogue-log</c>).
    /// </summary>
    public string CliLog(int replies, int voiced)
    {
        int lines = _buffer.TotalLines, window = _buffer.WindowRows, offset = _buffer.ScrollOffset, max = _buffer.MaxScroll;
        bool lastShown = lines == 0 || lines - 1 < offset + window;
        return $"dialogue-log lines={lines} window={window} offset={offset} max={max} "
             + $"end={(offset >= max ? "yes" : "no")} last-shown={(lastShown ? "yes" : "no")} "
             + $"replies-shown={_optionRowToIndex.Values.Distinct().Count()}/{replies} voiced={voiced}/{replies}";
    }

    /// <summary>Returns the 0-based index of the option at the given cell row, or -1.</summary>
    public int GetOptionIndexAt(int mx, int my)
        => _optionRowToIndex.TryGetValue(my, out int idx) ? idx : -1;

    /// <summary>
    /// Render the panel frame with a bottom status message, used during session setup
    /// (LLM slot acquisition) before any dialogue content exists. Keeping the same
    /// bordered frame as the narration panel avoids a black flash during the transition.
    /// </summary>
    public void RenderSetupFrame(string message, string? error = null)
    {
        Clear();
        RenderPortraits(pcLit: false, npcLit: false);
        RenderHeader();
        DrawHorizontalLine(_layout.TOP_PADDING + 1);

        if (error != null)
        {
            ShowError(error);
            DrawStatusBar("Error — press ESC to exit.");
        }
        else
        {
            // Keep the shared history visible (dimmed) under the progress bar — without it the log
            // area is empty for the whole slot-acquisition beat, which reads as a black flash
            // between the narration frame and the first dialogue frame.
            RenderLog(_layout.NARRATIVE_HEIGHT - FooterRows);
            DimContent();
            RenderCenterProgressBar();
            RenderWaitingStatus(message);
        }
    }

    // ── Main render entry ──────────────────────────────────────────────────────

    public void Render(DialogueSessionState state, DiceRollComponent dice, PreviewSnapshot preview, bool previewHovered)
    {
        Clear();
        _optionRowToIndex.Clear();

        // The footer button is only rendered in the interactive states below; clear its
        // click region each frame so stale zones don't linger during dice/loading states.
        state.ExitButtonRegion = default;
        state.PreviewContinueRegion = default;

        // Header: NPC name/affinity. Always rendered — while the LLM is generating it's
        // greyed out along with the rest of the panel (see below) rather than replaced.
        string? generating = state.ErrorMessage == null ? BuildGeneratingText(state) : null;

        // Who is in the light: the one whose turn it is. What the person spoken to says is the one
        // preview with no mind's picture, and it is written into the log, not over it.
        bool npcLine = preview.Active && preview.Picture == null;
        bool pcLit, npcLit;
        if (state.ErrorMessage != null || state.IsDiceRollActive || (preview.Active && !npcLine))
            (pcLit, npcLit) = (false, false);                       // a mind writes, the dice roll
        else if (npcLine || state.IsLoadingNpcReplica || state.IsLoadingReaction)
            (pcLit, npcLit) = (false, true);                        // they speak
        else if (state.ConversationEnded)
            (pcLit, npcLit) = (true, true);
        else if (state.IsLoadingReply)
            (pcLit, npcLit) = (false, false);                       // the mind asked is about to write
        else
            (pcLit, npcLit) = (true, false);                        // the speaker chooses
        _inlineLine = npcLine;
        RenderPortraits(pcLit, npcLit);

        RenderHeader();
        DrawHorizontalLine(_layout.TOP_PADDING + 1);

        if (state.ErrorMessage != null)
        {
            ShowError(state.ErrorMessage);
            state.ExitButtonRegion = RenderExitButton("END", state.IsExitButtonHovered);
            DrawStatusBar("Error — end to exit.");
            return;
        }

        // What the person spoken to says, as it is said: under the log's last line, the log giving it
        // the rows it needs, and its CONTINUE where the footer button stands once the line is whole.
        if (npcLine)
        {
            var said = NpcLineRows(preview);
            int rows = Math.Max(1, _layout.NARRATIVE_HEIGHT - FooterRows - said.Count);
            int y = RenderLog(rows, state);
            foreach (var (text, label) in said)
            {
                if (y > _layout.CONTENT_END_Y - FooterRows) break;
                int lx = _layout.CONTENT_START_X;
                if (label > 0)
                {
                    _terminal.Text(lx, y, text[..label], Config.NarrativeUI.HeaderColor, Config.NarrativeUI.BackgroundColor);
                    _terminal.Text(lx + label, y, text[label..], Config.NarrativeUI.ActionNormalColor, Config.NarrativeUI.BackgroundColor);
                }
                else _terminal.Text(lx, y, text, Config.NarrativeUI.ActionNormalColor, Config.NarrativeUI.BackgroundColor);
                y++;
            }
            if (preview.Ready)
            {
                var b = RenderExitButton("CONTINUE", previewHovered);
                state.PreviewContinueRegion = (b.X, b.Y, b.Width);
                RenderFooter();
            }
            else RenderWaitingStatus($"{Cathedral.Game.Npc.NpcLabelResolver.ShortLabelCapitalized(_npc)} speaks…");
            return;
        }

        // Bottom rows are reserved for the footer exit button (END / INTERRUPT); the replies are
        // ordinary buffer lines inside the log window, so no extra area is reserved for them.
        RenderLog(_layout.NARRATIVE_HEIGHT - FooterRows, state);

        // Dice overlay: the conversation stays visible but greyed out underneath a
        // small dice box — same presentation as fight mode.
        if (state.IsDiceRollActive)
        {
            RenderDiceComponent(dice, state.IsContinueHovered);
            DrawStatusBar(state.IsDiceRolling
                ? "Rolling..."
                : (dice.IsCurrentlySuccess ? "SUCCESS — click to continue." : "FAILURE — click to continue."));
            return;
        }

        // A mind's box (the reply it was asked for, the emotion at the end). Shown for the whole
        // life of the preview session, so it precedes the plain generating branch below.
        if (preview.Active)
        {
            var region = RenderPreviewBox(preview, previewHovered);
            state.PreviewContinueRegion = region.Present ? (region.X, region.Y, region.Width) : default;
            RenderWaitingStatus(generating ?? "A mind speaks…");
            return;
        }

        // LLM generating: grey out the whole panel (header included), with a centered
        // progress bar animation and the waiting message (animated ellipsis) on the footer.
        if (generating != null)
        {
            DimContent();
            RenderCenterProgressBar();
            RenderWaitingStatus(generating);
            return;
        }

        // Footer button — same placement as the narration panel: END once the
        // conversation has ended, INTERRUPT to walk away mid-conversation.
        state.ExitButtonRegion = RenderExitButton(
            state.ConversationEnded ? "END" : "INTERRUPT",
            state.IsExitButtonHovered);

        RenderFooter();
    }

    /// <summary>
    /// The line being said, wrapped to the log: a blank row, then "Label: text" as the log will keep
    /// it once CONTINUE commits it, each row with the length of the label it opens with (0 after the
    /// first).
    /// </summary>
    private List<(string Text, int Label)> NpcLineRows(PreviewSnapshot preview)
    {
        string label = $"{Cathedral.Game.Npc.NpcLabelResolver.ShortLabelCapitalized(_npc)}: ";
        string said = string.Join(" ", System.Linq.Enumerable.Select(preview.Segments, seg => seg.Text)).Trim();
        int maxW = _scrollbarX - _layout.CONTENT_START_X;
        var rows = new List<(string, int)> { ("", 0) };
        var wrapped = WrapText(label + said, maxW);
        for (int i = 0; i < wrapped.Count; i++)
            rows.Add((wrapped[i], i == 0 ? Math.Min(label.Length, wrapped[i].Length) : 0));
        return rows;
    }

    // ── The portraits ──────────────────────────────────────────────────────────

    /// <summary>
    /// The window above the log: the speaker's face at the top left, the person spoken to at the top
    /// right, each in a double frame with its name on the frame's foot, and between them a thin rule
    /// with a lozenge. A face in the dark is drawn at <see cref="Shade"/> of its light and its frame
    /// in grey. Drawn in the panel's top padding, which no dimming reaches: the light is this
    /// method's alone. The faces are the half cells of the terminal's fine layer, so they are drawn
    /// before any box, which then hides what it covers of them.
    /// </summary>
    private void RenderPortraits(bool pcLit, bool npcLit)
    {
        _lit = (pcLit, npcLit);
        Vector4 ground = Config.NarrativeUI.BackgroundColor;
        int left = _layout.LEFT_PADDING, width = _layout.TERMINAL_WIDTH - _layout.LEFT_PADDING - _layout.RIGHT_PADDING;
        _terminal.FillRect(left, BandTop, width, BandBottom - BandTop + 1, ' ', Config.Colors.White, Config.Colors.Black);
        _terminal.DrawBox(left, BandTop, width, BandBottom - BandTop + 1, BoxStyle.Single, Config.NarrativeUI.SeparatorColor, Config.Colors.Black);

        // The rule between the two frames, and the lozenge at its middle.
        int mid = (PcFrameX + FrameW + NpcFrameX) / 2;
        int midY = (FaceY + FrameBottom) / 2;
        for (int y = FaceY + 1; y < FrameBottom - 1; y++)
        {
            if (y == midY - 1 || y == midY) continue;
            _terminal.SetCell(mid - 1, y, '▕', Config.Colors.DarkGray20, Config.Colors.Black);
            _terminal.SetCell(mid, y, '▏', Config.Colors.DarkGray20, Config.Colors.Black);
        }
        Vector4 gem = pcLit || npcLit ? Config.Colors.DarkYellowGrey : Config.Colors.DarkGray35;
        _terminal.SetCell(mid - 1, midY - 1, '◢', gem, Config.Colors.Black);
        _terminal.SetCell(mid,     midY - 1, '◣', gem, Config.Colors.Black);
        _terminal.SetCell(mid - 1, midY,     '◥', gem, Config.Colors.Black);
        _terminal.SetCell(mid,     midY,     '◤', gem, Config.Colors.Black);

        _pcShown  = Face(_speaker, PcFrameX, pcLit, _speaker.DisplayName);
        _npcShown = Face(_npc.Combatant, NpcFrameX, npcLit, Cathedral.Game.Npc.NpcLabelResolver.ShortLabelCapitalized(_npc));
    }

    /// <summary>One framed face; true when the face itself is drawn, false while it is being made.</summary>
    private bool Face(PartyMember who, int frameX, bool lit, string name)
    {
        Vector4 frame = lit ? Config.Colors.MediumYellow : Config.Colors.DarkGray35;
        _terminal.DrawBox(frameX, FrameTop, FrameW, FrameBottom - FrameTop + 1, BoxStyle.Double, frame, Config.Colors.Black);
        string title = $" {name} ";
        if (title.Length > FrameW - 4) title = title[..(FrameW - 5)] + "… ";
        _terminal.Text(frameX + (FrameW - title.Length) / 2, FrameBottom, title,
            lit ? Config.Colors.BrightYellow : Config.Colors.DarkGray40, Config.Colors.Black);

        // Until the face is done, the latest frame of its making; the panel is drawn every frame, so it moves.
        var face = PortraitPictures.Show(who);
        if (face.Art == null)
        {
            _terminal.Text(frameX + 1 + (PortraitPictures.CellsW - 15) / 2, FaceY + PortraitPictures.CellsH / 2,
                "a face forms...", Config.Colors.DarkGray40, Config.Colors.Black);
            return false;
        }
        PictureCells.DrawHalves(_terminal, face.Art, frameX + 1, FaceY,
            lit ? c => c : c => new Vector4(c.X * Shade, c.Y * Shade, c.Z * Shade, c.W));
        return face.Done;
    }

    /// <summary>The generating-status message for the current loading state, or null when idle.</summary>
    private string? BuildGeneratingText(DialogueSessionState state)
    {
        if (state.IsLoadingReaction)   return $"{Cathedral.Game.Npc.NpcLabelResolver.ShortLabelCapitalized(_npc)} reacts…";
        if (state.IsLoadingNpcReplica) return $"{Cathedral.Game.Npc.NpcLabelResolver.ShortLabelCapitalized(_npc)} is thinking…";
        if (state.IsLoadingReply)      return "A mind speaks…";
        return null;
    }

    // ── Header ─────────────────────────────────────────────────────────────────

    private void RenderHeader()
    {
        int y = _layout.TOP_PADDING;

        // Left: NPC name
        _terminal.Text(_layout.CONTENT_START_X, y,
            $"• {Cathedral.Game.Npc.NpcLabelResolver.ShortLabelCapitalized(_npc)}",
            Config.NarrativeUI.HeaderColor, Config.NarrativeUI.BackgroundColor);

        // Centre: affinity label
        var    affinity = _npc.AffinityTable.GetLevel(_partyMemberId);
        string label    = affinity.ToShortLabel();
        int    labelX   = (_layout.TERMINAL_WIDTH - label.Length) / 2;
        _terminal.Text(labelX, y, label,
            Config.NarrativeUI.LoadingColor, Config.NarrativeUI.BackgroundColor);

        // Right: "Affinity dice ⟐ ⟐ ○ ○ ○". The count is BonusDice(), not the raw enum value, so
        // Suspicious reads as zero rather than as a maxed-out bar.
        int bonus = affinity.BonusDice();
        int barX  = _layout.TERMINAL_WIDTH - _layout.RIGHT_PADDING - 1 - DiceBarWidth("Affinity dice ", 5);
        if (barX > labelX + label.Length + 2)
            DrawDiceBar(barX, y, "Affinity dice ", bonus, 5);
    }

    // ── Dice bars (shared by the header's affinity and the footer's beauty/attire) ──

    /// <summary>
    /// One "Label ⟐ ⟐ ○ ○ ○" bar: <paramref name="filled"/> earned dice out of <paramref name="max"/>
    /// slots. The earned pips use the same level indicator as a modus mentis header in narration,
    /// because they mean the same thing — dice this contributes to the conversation's single check
    /// (see <c>DialogueTreeController.BeginResolution</c>). Earned pips are dice gold and empty ones
    /// dimmed; a single flat colour would make the whole bar read as dice you have.
    /// </summary>
    private void DrawDiceBar(int x, int y, string label, int filled, int max)
    {
        _terminal.Text(x, y, label, Config.NarrativeUI.StatusBarColor, Config.NarrativeUI.BackgroundColor);

        int pipsX = x + label.Length;
        for (int i = 0; i < max; i++)
        {
            // Pips are space-separated, so pip i sits two cells apart from its neighbour.
            _terminal.SetCell(pipsX + i * 2, y,
                i < filled ? Config.Symbols.ModusMentisLevelIndicator : '○',
                i < filled ? Config.NarrativeUI.DiceGoldColor : Config.NarrativeUI.DimmedContentColor,
                Config.NarrativeUI.BackgroundColor);
        }
    }

    /// <summary>Cells <see cref="DrawDiceBar"/> occupies — label plus space-separated pips.</summary>
    private static int DiceBarWidth(string label, int max)
        => label.Length + Math.Max(0, max * 2 - 1);

    // ── Log (conversation text + inline reply lines) ───────────────────────────

    /// <summary>
    /// Renders the shared-history log window (top <paramref name="logRows"/> rows of the content
    /// area) plus its scrollbar, and returns the row just below the window. Shared by the live
    /// render and <see cref="RenderSetupFrame"/>, so the log never disappears between frames.
    /// Live dialogue-option lines get their own styling and click rows; pass a null
    /// <paramref name="state"/> (setup frame) to render them without hover feedback.
    /// </summary>
    private int RenderLog(int logRows, DialogueSessionState? state = null)
    {
        var lines = _buffer.GetVisibleLines(logRows);

        int maxW    = _scrollbarX - _layout.CONTENT_START_X;
        int screenY = _layout.CONTENT_START_Y;
        foreach (var line in lines)
        {
            if (line.Type == LineType.DialogueOption && !line.IsHistory)
            {
                RenderOptionLine(line, screenY, maxW, state);
            }
            else if (line.Type == LineType.Report)
            {
                // The conversation's outcome chips, drawn exactly as the narration panel draws an
                // action's — history strips the Report reference, so those fall through to grey text.
                RenderReportChip(line, screenY, line.IsHistory ? Config.NarrativeUI.HistoryColor : null);
                if (line.Report == null && !string.IsNullOrEmpty(line.Text))
                    _terminal.Text(_layout.CONTENT_START_X, screenY, line.Text.TrimEnd(),
                        Config.NarrativeUI.HistoryColor, Config.NarrativeUI.BackgroundColor);
            }
            else if (!string.IsNullOrEmpty(line.Text))
            {
                string t = line.Text.Length > maxW ? line.Text[..maxW] : line.Text;
                _terminal.Text(_layout.CONTENT_START_X, screenY, t,
                    ColorFor(line), Config.NarrativeUI.BackgroundColor);
            }
            screenY++;
        }

        // Scrollbar (reflects position in the whole shared history, measured against the log's own
        // window, the one the buffer scrolls in)
        RenderScrollbar(_buffer.TotalLines, _buffer.ScrollOffset, false, _buffer.WindowRows, _buffer.MaxScroll);
        return screenY;
    }

    /// <summary>
    /// One wrapped line of a selectable reply, straight from the scroll buffer: a button with the
    /// mind's name until the mind has spoken, then its reply. The reply has three visual states, driven by the source block's <c>SelectedDialogueOptionIndex</c>: still choosing
    /// (clickable, hover-highlit, skill bracket coloured like narration action lines), the chosen
    /// reply after a pick (player colour), and its rejected siblings (greyed out).
    /// </summary>
    private void RenderOptionLine(RenderedLine line, int y, int maxW, DialogueSessionState? state)
    {
        int    idx      = line.DialogueOptionIndex;
        int    selected = line.SourceBlock?.SelectedDialogueOptionIndex ?? -1;
        string text     = line.Text.Length > maxW ? line.Text[..maxW] : line.Text;
        int    x        = _layout.CONTENT_START_X;

        if (selected >= 0)
        {
            // A resolved group: what the player said keeps the player's colour, the rest grey out.
            _terminal.Text(x, y, text,
                idx == selected ? Config.Colors.LightPurple : Config.NarrativeUI.DimmedContentColor,
                Config.NarrativeUI.BackgroundColor);
            return;
        }

        // Live group — register the click row and apply hover styling.
        _optionRowToIndex[y] = idx;
        bool    hovered   = state != null && idx == state.HoveredOptionIndex;
        Vector4 bg        = hovered ? Config.NarrativeUI.ActionHoverBackgroundColor : Config.NarrativeUI.BackgroundColor;
        Vector4 textFg    = hovered ? Config.NarrativeUI.ActionHoverColor           : Config.NarrativeUI.ActionNormalColor;
        Vector4 bracketFg = hovered ? Config.NarrativeUI.ActionHoverColor           : Config.Colors.DarkYellowGrey;

        // A mind not asked yet: its tag as a button, where the reply's own tag will stand, and beside
        // it what pressing it does while it is hovered.
        if (line.SourceBlock?.DialogueOptions?[idx].Text == null)
        {
            _terminal.Text(x, y, "> ", Config.NarrativeUI.NarrativeColor, Config.NarrativeUI.BackgroundColor);
            _terminal.Text(x + 2, y, text[2..],
                hovered ? Config.NarrativeUI.ContinueButtonHoverColor           : Config.NarrativeUI.MindButtonColor,
                hovered ? Config.NarrativeUI.ContinueButtonHoverBackgroundColor : Config.NarrativeUI.MindButtonBackgroundColor);
            string note = hovered ? " let it speak" : " …";
            if (text.Length + note.Length <= maxW)
                _terminal.Text(x + text.Length, y, note,
                    hovered ? Config.NarrativeUI.ActionHoverColor : Config.NarrativeUI.DimmedContentColor,
                    Config.NarrativeUI.BackgroundColor);
            return;
        }

        // First lines read "> [Skill ▪▪] “…”"; continuation lines are plain indented text.
        int close = text.StartsWith("> [") ? text.IndexOf(']') : -1;
        if (close < 0)
        {
            _terminal.Text(x, y, text, textFg, bg);
            return;
        }

        // The run of level dots directly before the closing bracket gets the dice colour.
        int dotsStart = close;
        while (dotsStart > 3 && text[dotsStart - 1] == Config.Symbols.ModusMentisLevelIndicator)
            dotsStart--;

        _terminal.Text(x, y, "> ", Config.NarrativeUI.NarrativeColor, Config.NarrativeUI.BackgroundColor);
        _terminal.Text(x + 2,         y, text[2..dotsStart],     bracketFg, bg);
        _terminal.Text(x + dotsStart, y, text[dotsStart..close], Config.NarrativeUI.LoadingColor, bg);
        _terminal.Text(x + close,     y, "]",                    bracketFg, bg);
        if (close + 1 < text.Length)
            _terminal.Text(x + close + 1, y, text[(close + 1)..], textFg, bg);
    }

    /// <summary>
    /// Colour for one buffer line. Mirrors <c>NarrativeUI.RenderHistoryLine</c> so a line looks the
    /// same whichever panel is showing it.
    /// </summary>
    private static Vector4 ColorFor(RenderedLine line)
    {
        if (line.IsHistory)
            return line.Type == LineType.Separator
                ? Config.NarrativeUI.SeparatorColor
                : Config.NarrativeUI.HistoryColor;

        return line.Type switch
        {
            LineType.Separator => Config.NarrativeUI.SeparatorColor,
            LineType.Header    => Config.NarrativeUI.ModusMentisHeaderColor,
            _ => line.BlockType switch
            {
                NarrationBlockType.PlayerSpeaking => Config.Colors.LightPurple,
                NarrationBlockType.Outcome        => Config.NarrativeUI.StatusBarColor,
                _                                 => Config.NarrativeUI.NarrativeColor,
            },
        };
    }

    // ── Footer ─────────────────────────────────────────────────────────────────

    /// <summary>
    /// The status-bar row while the conversation is the player's to act on: who is doing the talking
    /// (left), what their face is worth (centre), and what their dress is worth to <em>this</em> NPC's
    /// standing (right). The two bars are the halves of the pool that neither the header's affinity
    /// bar nor the replies themselves account for, so between the three the player can see the whole
    /// check before committing to a branch.
    ///
    /// Attire is judged against the NPC's own social standing; an archetype with no standing (an
    /// animal, an unnamed bystander) reads nobody's clothes, and its bar is drawn empty rather than
    /// omitted — a missing bar would read as a layout bug, an empty one as "your coat means nothing
    /// here", which is the truth.
    /// </summary>
    private void RenderFooter()
    {
        // Draws the separator and blanks the row; the three segments are laid over it.
        DrawStatusBar("");

        int y = _layout.STATUS_BAR_Y;

        string speaker = $"• {_speaker.DisplayName}";
        _terminal.Text(_layout.CONTENT_START_X, y, speaker,
            Config.NarrativeUI.HeaderColor, Config.NarrativeUI.BackgroundColor);

        var social       = _npc.Archetype is NamedNpcArchetype named ? named.Social : (SocialCategory?)null;
        int attireDice   = social is { } sc ? WearingDialogueBonus.For(_speaker, sc) : 0;
        int beautyDice   = _speaker.BeautyDice;
        int maxBeauty    = Math.Max(1, _speaker.MaxBeautyDice);

        const string beautyLabel = "Countenance ";
        const string attireLabel = "Attire ";

        int attireW = DiceBarWidth(attireLabel, WearingDialogueBonus.MaxDice);
        int attireX = _layout.TERMINAL_WIDTH - _layout.RIGHT_PADDING - 1 - attireW;

        int beautyW = DiceBarWidth(beautyLabel, maxBeauty);
        int beautyX = (_layout.TERMINAL_WIDTH - beautyW) / 2;

        // Narrow terminals lose the bars rather than overprinting the name or each other; the same
        // guard the header uses for its affinity bar.
        int speakerEnd = _layout.CONTENT_START_X + speaker.Length;
        if (beautyX > speakerEnd + 2 && beautyX + beautyW + 2 < attireX)
        {
            DrawDiceBar(beautyX, y, beautyLabel, beautyDice, maxBeauty);
            DrawDiceBar(attireX, y, attireLabel, attireDice, WearingDialogueBonus.MaxDice);
        }
        else if (attireX > speakerEnd + 2)
        {
            DrawDiceBar(attireX, y, attireLabel, attireDice, WearingDialogueBonus.MaxDice);
        }
    }
}
