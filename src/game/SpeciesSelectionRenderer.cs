// SpeciesSelectionRenderer.cs — the box a new run's second choice is made in: which of the chosen
// world's human species to be born one of. Drawn over the sky of the world-selection screen.
using System;
using System.Collections.Generic;
using System.Linq;
using OpenTK.Mathematics;
using Cathedral.Game.AreaArt;
using Cathedral.Game.Narrative;
using Cathedral.Terminal;
using Cathedral.Terminal.Utils;

namespace Cathedral.Game
{
    /// <summary>
    /// The species box: the world's peoples down the left (four to twelve, <see cref="Peoples.Of"/>),
    /// a face of the one chosen in the middle, and what it is on the right — its look and its five
    /// pools of organ points, which are what the anatomy screen that follows lets the player spend.
    ///
    /// <para>Shown after a moon is confirmed and <b>before the run is started</b>: the peoples are a
    /// function of the world's seed alone, so nothing has to be built to show them, and CANCEL goes
    /// back to the moons having spent nothing — no save erased, no demo run counted.</para>
    /// </summary>
    public sealed class SpeciesSelectionRenderer
    {
        private readonly TerminalHUD _terminal;
        private int _hoverX = -1, _hoverY = -1;

        public int Ordinal { get; }
        public int WorldSeed { get; }
        public IReadOnlyList<People> Peoples { get; }
        public int Selected { get; private set; }

        public const int BoxW = 96;
        public const int BoxH = 52;
        private const int ListW = 20;

        private int _boxX, _boxY, _listX, _listY, _picX, _picY, _infoX;
        private int _confirmX, _cancelX, _buttonY;
        private const string ConfirmLabel = "[ CONFIRM ]";
        private const string CancelLabel  = "[ CANCEL ]";

        public SpeciesSelectionRenderer(TerminalHUD terminal, int ordinal, int worldSeed)
        {
            _terminal = terminal;
            Ordinal = ordinal;
            WorldSeed = worldSeed;
            Peoples = Cathedral.Game.Narrative.Peoples.Of(worldSeed);
            Selected = 0;
            Layout();
            // The chosen people's face is made at once, with its frames; the others behind it, one at a time.
            PortraitPictures.ShowSample(SelectedPeople, SampleMale(SelectedPeople), SampleAge, SampleSeed(SelectedPeople));
            foreach (var p in Peoples) PortraitPictures.QueueSample(p, SampleMale(p), SampleAge, SampleSeed(p));
        }

        private void Layout()
        {
            _boxX = (_terminal.Width - BoxW) / 2;
            _boxY = (_terminal.Height - BoxH) / 2;
            _listX = _boxX + 2;
            _listY = _boxY + 5;
            _picX = _boxX + 2 + ListW + 1;
            _picY = _boxY + 4;
            _infoX = _picX + PortraitPictures.CellsW + 2;
            _buttonY = _boxY + BoxH - 2;
            _cancelX = _boxX + BoxW / 4 - CancelLabel.Length / 2;
            _confirmX = _boxX + 3 * BoxW / 4 - ConfirmLabel.Length / 2;
        }

        // The face a people is shown by: one of them, of a sex its seed chooses, grown.
        public const float SampleAge = 0.35f;
        public static bool SampleMale(People p) => (p.Seed & 1) == 0;
        public static uint SampleSeed(People p) => unchecked((uint)p.Seed * 2654435761u);

        public void SetHover(int x, int y) { _hoverX = x; _hoverY = y; }

        public void Select(int index)
        {
            if (index >= 0 && index < Peoples.Count) Selected = index;
        }

        public People SelectedPeople => Peoples[Selected];

        /// <summary>The list row under the cell, or -1.</summary>
        public int RowAt(int x, int y)
        {
            int i = y - _listY;
            return x >= _listX && x < _listX + ListW && i >= 0 && i < Peoples.Count ? i : -1;
        }

        public bool IsOverConfirm(int x, int y) => y == _buttonY && x >= _confirmX && x < _confirmX + ConfirmLabel.Length;
        public bool IsOverCancel(int x, int y)  => y == _buttonY && x >= _cancelX && x < _cancelX + CancelLabel.Length;

        public (int X, int Y) ConfirmCell() => (_confirmX + 1, _buttonY);
        public (int X, int Y) CancelCell()  => (_cancelX + 1, _buttonY);
        public (int X, int Y) RowCell(int i) => (_listX + 1, _listY + i);

        /// <summary>What the pointer is over, for the hover tick and the click sound.</summary>
        public string? HoveredId(int x, int y)
            => IsOverConfirm(x, y) ? "species-confirm"
             : IsOverCancel(x, y) ? "species-cancel"
             : RowAt(x, y) is int r and >= 0 && r != Selected ? $"species-row:{r}"
             : null;

        public void Draw()
        {
            var bg = Config.WorldSelectionUI.BackgroundColor;
            var solid = new Vector4(0.03f, 0.025f, 0.02f, 0.94f);
            for (int dy = 0; dy < BoxH; dy++)
                for (int dx = 0; dx < BoxW; dx++)
                    _terminal.SetCell(_boxX + dx, _boxY + dy, ' ', Config.WorldSelectionUI.BorderColor, solid);
            _terminal.DrawBox(_boxX, _boxY, BoxW, BoxH, BoxStyle.Double, Config.WorldSelectionUI.BorderColor, solid);

            string title = $"── THE PEOPLES OF {Cathedral.Glyph.SkyMoons.Name(Ordinal).ToUpperInvariant()} ──";
            _terminal.Text(_boxX + (BoxW - title.Length) / 2, _boxY + 1, title, Config.WorldSelectionUI.TitleColor, solid);
            string hint = "choose whose child you will have been";
            _terminal.Text(_boxX + (BoxW - hint.Length) / 2, _boxY + 2, hint, Config.Colors.DarkGray40, solid);

            // The list.
            _terminal.Text(_listX, _listY - 2, "SPECIES", Config.WorldSelectionUI.LabelColor, solid);
            for (int i = 0; i < Peoples.Count; i++)
            {
                bool sel = i == Selected, hov = RowAt(_hoverX, _hoverY) == i;
                string label = (sel ? "► " : "  ") + Peoples[i].Name;
                label = label.PadRight(ListW);
                var fg = sel ? Colors.Black : hov ? Config.WorldSelectionUI.NameColor : Config.WorldSelectionUI.ValueColor;
                var back = sel ? Config.WorldSelectionUI.NameColor : solid;
                _terminal.Text(_listX, _listY + i, label, fg, back);
            }
            for (int y = _boxY + 4; y < _buttonY - 1; y++)
                _terminal.SetCell(_picX - 1, y, '│', Config.Colors.DarkGray35, solid);

            // The details.
            var p = SelectedPeople;
            int y0 = _picY;
            _terminal.Text(_infoX, y0, p.Name.ToUpperInvariant(), Config.WorldSelectionUI.NameColor, solid);
            Row(y0 + 2, "Skin", Word(p.Skin.ToString()));
            Row(y0 + 3, "Eyes", $"{Word(p.Eyes.ToString())}, {Word(p.EyeShape.ToString())}");
            Row(y0 + 4, "Hair", $"{Word(p.Hair.ToString())}, {Word(p.HairShape.ToString())}");

            _terminal.Text(_infoX, y0 + 7, "ORGAN POINTS", Config.WorldSelectionUI.LabelColor, solid);
            for (int r = 0; r < Cathedral.Game.Narrative.Peoples.Regions.Length; r++)
            {
                int yy = y0 + 9 + r * 3;
                int pool = p.Pools[r], max = Cathedral.Game.Narrative.Peoples.MaxPool(r);
                _terminal.Text(_infoX, yy, Cathedral.Game.Narrative.Peoples.RegionName(r), Config.WorldSelectionUI.ValueColor, solid);
                string n = pool.ToString();
                _terminal.Text(_boxX + BoxW - 2 - n.Length, yy, n, Config.WorldSelectionUI.NameColor, solid);
                for (int k = 0; k < max && k < 28; k++)
                    _terminal.SetCell(_infoX + k, yy + 1, k < pool ? '█' : '·',
                        k < pool ? Config.Colors.GoldYellow : Config.Colors.DarkGray35, solid);
            }
            string total = $"{Cathedral.Game.Narrative.Peoples.TotalPoints} points in all";
            _terminal.Text(_infoX, y0 + 25, total, Config.Colors.DarkGray40, solid);

            // The buttons.
            bool ch = IsOverCancel(_hoverX, _hoverY), cf = IsOverConfirm(_hoverX, _hoverY);
            _terminal.Text(_cancelX, _buttonY, CancelLabel,
                ch ? Config.WorldSelectionUI.CancelHoverTextColor : Config.WorldSelectionUI.CancelTextColor,
                ch ? Config.WorldSelectionUI.CancelHoverBackgroundColor : Config.WorldSelectionUI.CancelBackgroundColor);
            _terminal.Text(_confirmX, _buttonY, ConfirmLabel,
                cf ? Config.WorldSelectionUI.ConfirmHoverTextColor : Config.WorldSelectionUI.ConfirmTextColor,
                cf ? Config.WorldSelectionUI.ConfirmHoverBackgroundColor : Config.WorldSelectionUI.ConfirmBackgroundColor);

            // The face last: the half cells show only through cells nothing has written since.
            var art = PortraitPictures.ShowSample(p, SampleMale(p), SampleAge, SampleSeed(p)).Art;      // a frame of its making until done
            if (art != null) PictureCells.DrawHalves(_terminal, art, _picX, _picY, c => c);
            else _terminal.Text(_picX + 12, _picY + 19, "a face forms...", Config.Colors.DarkGray40, solid);
        }

        private void Row(int y, string label, string value)
        {
            _terminal.Text(_infoX, y, label, Config.WorldSelectionUI.LabelColor, new Vector4(0.03f, 0.025f, 0.02f, 0.94f));
            _terminal.Text(_infoX + 6, y, value, Config.WorldSelectionUI.ValueColor, new Vector4(0.03f, 0.025f, 0.02f, 0.94f));
        }

        private static string Word(string enumName) => enumName.ToLowerInvariant();

        /// <summary>Whether the chosen people's face is still being drawn: `wait` outlasts it.</summary>
        public bool CliFacePending
            => SelectedPeople is { } p && !PortraitPictures.ShowSample(p, SampleMale(p), SampleAge, SampleSeed(p)).Done;

        /// <summary>What a script reads of the box: the peoples, the chosen one and its pools.</summary>
        public IEnumerable<string> CliLines()
        {
            yield return $"species box world=\"{Cathedral.Glyph.SkyMoons.Name(Ordinal)}\" count={Peoples.Count} selected=\"{SelectedPeople.Name}\"";
            foreach (var p in Peoples)
                yield return $"species \"{p.Name}\" skin={Word(p.Skin.ToString())} eyes={Word(p.Eyes.ToString())} "
                           + $"eye-shape={Word(p.EyeShape.ToString())} hair={Word(p.Hair.ToString())} "
                           + $"hair-shape={Word(p.HairShape.ToString())} pools={string.Join(",", p.Pools)}"
                           + (p == SelectedPeople ? " chosen" : "");
        }
    }
}
