using System;
using System.Collections.Generic;
using OpenTK.Mathematics;
using Cathedral.Terminal;
using Cathedral.Game.Narrative;
using Cathedral.Game.Narrative.Memory;
using Cathedral.Game.Narrative.Routines;
using Cathedral.Game.Creation;

namespace Cathedral.Game.Management;

/// <summary>
/// Defines the available view tabs in the management menu.
/// </summary>
public enum ManagementTab
{
    Semblance,
    Anatomy,
    Inventory,
    Purse,
    Journal,
    Memory,
    Humors,
    Chorography,
    Bellic
}

/// <summary>
/// Renders and manages the protagonist/companion management menu.
/// Features a full-height left panel for navigation, body art in the center, and stats on the right.
///
/// Layout:
///   Cols  0-12 : Left panel (full height, subtle background)
///   Col  13    : Vertical separator
///   Cols 14-64 : Body art (centered, max 49 wide for beast or 40 wide for human)
///   Col  65    : Vertical separator
///   Cols 66-99 : Right panel (title + organ stats + footer)
/// </summary>
public class ManagementMenuRenderer
{
    private readonly TerminalHUD _terminal;
    private readonly Protagonist _protagonist;
    private readonly BodyArtViewer _bodyViewer;
    private readonly MemoryPanelRenderer _memoryPanel;
    private readonly HumorMenuRenderer _humorMenu;
    private readonly InventoryMenuRenderer _inventoryMenu;
    private readonly MentalMapsPanelRenderer _mapsPanel;
    private readonly BellicMenuRenderer _bellicMenu;
    private readonly JournalMenuRenderer _journalMenu;
    private readonly PurseMenuRenderer _purseMenu;
    private readonly SemblanceMenuRenderer _semblanceMenu;

    // ── Cached art data per anatomy type ─────────────────────────
    private readonly BodyArtData _humanArtData;
    private readonly Dictionary<string, BodyArtData> _creatureArtData = new();

    // ── Cached gear data per anatomy type ────────────────────────
    private readonly GearAnchorData _humanGearData;
    private readonly Dictionary<string, GearAnchorData> _creatureGearData = new();

    // ── Tab state ────────────────────────────────────────────────
    private ManagementTab _activeTab = ManagementTab.Semblance;
    private int _selectedCharacterIndex = 0; // 0 = protagonist, 1+ = companions

    // ── Tab definitions ──────────────────────────────────────────
    // Each tab's first letter is its key (drawn inverted in the M E N U list), so no two may share
    // one: the type initializer refuses the table if they do. That is why the place maps are
    // "Chorography" and not "Maps", beside "Memory".
    private static readonly TabDefinition[] AllTabs = CheckShortcuts(new[]
    {
        new TabDefinition("Semblance",   ManagementTab.Semblance,   AllCharacters: true),  // the face and the general figures
        new TabDefinition("Anatomy",     ManagementTab.Anatomy,     AllCharacters: true),
        new TabDefinition("Inventory",   ManagementTab.Inventory,   AllCharacters: true),
        new TabDefinition("Purse",       ManagementTab.Purse,       AllCharacters: true),  // the party's, whoever is selected
        new TabDefinition("Journal",     ManagementTab.Journal,     AllCharacters: false), // protagonist only
        new TabDefinition("Memory",      ManagementTab.Memory,      AllCharacters: true),
        new TabDefinition("Humors",      ManagementTab.Humors,      AllCharacters: true),
        new TabDefinition("Chorography", ManagementTab.Chorography, AllCharacters: false), // protagonist only
        new TabDefinition("Bellic",      ManagementTab.Bellic,      AllCharacters: true),
    });

    private static TabDefinition[] CheckShortcuts(TabDefinition[] tabs)
    {
        foreach (var t in tabs)
            if (!char.IsAsciiLetter(t.Label[0]))
                throw new InvalidOperationException($"Management tab {t.Label} does not begin with a letter key.");
        foreach (var clash in tabs.GroupBy(t => char.ToUpperInvariant(t.Label[0])).Where(g => g.Count() > 1))
            throw new InvalidOperationException(
                $"Management tabs {string.Join(", ", clash.Select(t => t.Label))} share the shortcut key {clash.Key}: " +
                "a tab's first letter is its key, so rename one.");
        return tabs;
    }

    // ── Hover state ──────────────────────────────────────────────
    private int _hoveredTabIndex = -1;
    private int _hoveredCharIndex = -1;
    private bool _backHovered;

    // ── Left panel layout (full height, no boxes) ────────────────
    private const int PanelLeft = 0;
    private const int PanelLeftW = 15;        // cols 0-14
    private const int SepCol = 15;            // vertical separator column
    private const int ContentX = 1;           // text content starts at col 2
    private const int ContentW = 13;          // usable text width inside panel

    // Panel background. Black rather than a near-black grey: the final dither layer
    // quantises the frame, and a flat 0.04 grey lands mid-step and breaks up into
    // visible pattern noise across the whole panel. Pure black quantises cleanly.
    private static readonly Vector4 PanelBg = new(0.0f, 0.0f, 0.0f, 1.0f);

    // Menu section (top of panel)
    private const int MenuTitleRow = 2;
    private const int MenuDividerRow = 3;
    private const int MenuFirstItemRow = 5;
    // Items at rows 5, 6, 7 (one per tab)

    // Party section: bottom-anchored just above the back button and sized to the party,
    // so it never overlaps BACK regardless of companion count (see RenderPartySection).

    // Back button (very bottom)
    private const int BackRow = 96;

    // ── Right panel layout ───────────────────────────────────────
    private const int RightTitleRow = 1;
    private const int RightSepRow = 3;
    private const int ContentStartRow = 4;
    private const int FooterSepRow = 92;

    /// <summary>
    /// Where the Anatomy tab's organ rows begin: below the two identity lines (anatomy, species) and
    /// the blank that separates them from the body regions. Other tabs start at
    /// <see cref="ContentStartRow"/> — only this one carries the identity block.
    /// </summary>
    private const int AnatomyStatsStartRow = ContentStartRow + 3;

    // ── Hit-test regions (computed on render) ────────────────────
    private readonly List<(int row, int tabIndex)> _tabHitRows = new();
    private readonly List<(int row, int charIndex)> _charHitRows = new();

    /// <summary>Callback for when the player clicks Back.</summary>
    public Action? OnBack { get; set; }

    /// <summary>Callback invoked when the player successfully consumes an item (for audio feedback).</summary>
    public Action? OnItemConsumed { get; set; }

    /// <summary>
    /// Fired with a location id when the Chorography tab focuses a mental map (selection change or tab
    /// activation). The host centers the world camera so the minimap porthole shows that location.
    /// </summary>
    public Action<int>? OnMapLocationFocused { get; set; }

    /// <summary>Fired when the Chorography tab is left (tab switch or Back) so the host can restore camera/world state.</summary>
    public Action? OnMapsPortholeClosed { get; set; }

    /// <summary>
    /// The screen cell of a card on the Chorography tab's map, by its area's name, panned into view first;
    /// null off the Chorography tab or when no card has that name.
    /// </summary>
    public (int X, int Y)? CliMapCardCell(string areaName)
    {
        if (_activeTab != ManagementTab.Chorography) return null;
        var cell = _mapsPanel.CliCardCell(areaName, _protagonist);
        Render();
        return cell;
    }

    /// <summary>
    /// The screen cell of an organ part on the Anatomy tab's body art, by part id; null off that tab
    /// or when the art draws no such part.
    /// </summary>
    public (int X, int Y)? CliOrganPartCell(string organPartId)
        => _activeTab == ManagementTab.Anatomy ? _bodyViewer.CliCellOfOrganPart(organPartId) : null;

    /// <summary>The screen cell of one place of a humor queue (0 = the entry); null off the Humors tab.</summary>
    public (int X, int Y)? CliHumorCell(string organId, int index)
        => _activeTab == ManagementTab.Humors ? _humorMenu.CliCellOf(organId, index) : null;

    /// <summary>Takes the Chorography tab's pointer label down (the menu is being left).</summary>
    public void HideMapLabel() => _mapsPanel.HideLabel();

    /// <summary>The Chorography tab is left: its pointer label comes down, and the host restores the world.</summary>
    private void CloseMapsTab()
    {
        _mapsPanel.HideLabel();
        OnMapsPortholeClosed?.Invoke();
    }

    /// <summary>
    /// How a routine's person stands with the protagonist, by location id and persistent NPC id — the
    /// host owns the location memory this is read from. See <see cref="MentalMapsPanelRenderer.RelationLookup"/>.
    /// </summary>
    public Func<int, string, (Cathedral.Game.Dialogue.Affinity.AffinityLevel Level, bool Enemy)?>? RoutineRelationLookup
    {
        get => _mapsPanel.RelationLookup;
        set => _mapsPanel.RelationLookup = value;
    }

    /// <summary>
    /// Shows the first routine of a kind on the Chorography tab, on the newest map holding one, for
    /// <c>--cli</c>. False for an unknown kind or when no map holds one.
    /// </summary>
    public bool CliSelectRoutineCategory(string id)
    {
        var category = Cathedral.Game.Narrative.Routines.RoutineCategories.All
            .Cast<Cathedral.Game.Narrative.Routines.RoutineCategory?>()
            .FirstOrDefault(c => c!.Value.CliId() == id.ToLowerInvariant());
        if (category == null || !CliSelectTab("Chorography")) return false;
        if (!_mapsPanel.SelectRoutineOfKind(category.Value, _protagonist)) return false;
        Render();
        return true;
    }

    /// <summary>
    /// Presses the Chorography tab's next (1) or previous (-1) routine arrow, for <c>--cli</c>. False
    /// off that tab or when the map shown has fewer than two routines.
    /// </summary>
    public bool CliStepRoutine(int step)
    {
        if (_activeTab != ManagementTab.Chorography || !_mapsPanel.StepRoutine(step, _protagonist)) return false;
        Render();
        return true;
    }

    /// <summary>
    /// A scene of a remembered location, handed its mental map, for the Chorography tab to draw. The host
    /// builds and caches it. See <see cref="MentalMapsPanelRenderer.SceneFor"/>.
    /// </summary>
    public Func<int, Cathedral.Game.Scene.Scene?>? MapSceneFor
    {
        get => _mapsPanel.SceneFor;
        set => _mapsPanel.SceneFor = value;
    }

    public ManagementMenuRenderer(TerminalHUD terminal, Protagonist protagonist, BodyArtData artData,
                                   PopupTerminalHUD? popup = null)
    {
        _terminal = terminal ?? throw new ArgumentNullException(nameof(terminal));
        _protagonist = protagonist ?? throw new ArgumentNullException(nameof(protagonist));

        _humanArtData = artData;
        _humanGearData = GearAnchorData.Load("assets/art/body/human");

        _bodyViewer = new BodyArtViewer(terminal, protagonist, artData)
        {
            ArtOffsetX = SepCol + 1,  // left boundary of the middle panel
            StatsStartRow = AnatomyStatsStartRow,
            ShowScoreEditControls = false,
            ShowClickHints = false
        };
        _bodyViewer.ComputeLayout();
        // Apply initial centering for the protagonist (human art, full height → no-op offsets)
        _bodyViewer.ArtOffsetX = SepCol + 1;   // = 14 after layout updates
        _bodyViewer.ArtOffsetY = 0;

        _memoryPanel = new MemoryPanelRenderer(terminal, popup);
        _mapsPanel = new MentalMapsPanelRenderer(terminal, popup);
        _mapsPanel.OnMapFocused = locId => OnMapLocationFocused?.Invoke(locId);

        _inventoryMenu = new InventoryMenuRenderer(terminal, _bodyViewer, _humanGearData, popup);
        _inventoryMenu.OnItemConsumed = () => { Render(); OnItemConsumed?.Invoke(); };

        var humorArtData = HumorArtData.Load("assets/art/humors");
        var heparMap     = HumorQueuePositionMap.Load("assets/art/humors/hepar.txt",    "hepar");
        var paunchMap    = HumorQueuePositionMap.Load("assets/art/humors/paunch.txt",   "paunch");
        var pulmonesMap  = HumorQueuePositionMap.Load("assets/art/humors/pulmones.txt", "pulmones");
        var spleenMap    = HumorQueuePositionMap.Load("assets/art/humors/spleen.txt",   "spleen");
        _humorMenu = new HumorMenuRenderer(terminal, humorArtData, heparMap, paunchMap, pulmonesMap, spleenMap);
        _bellicMenu = new BellicMenuRenderer(terminal);
        _journalMenu = new JournalMenuRenderer(terminal);
        _purseMenu = new PurseMenuRenderer(terminal);
        _semblanceMenu = new SemblanceMenuRenderer(terminal);
    }

    /// <summary>
    /// Tabs that draw their own full-width title over the body-art area, so the shared right-panel
    /// header, its separator and its footer stay off.
    /// </summary>
    private static bool OwnsWholeScreen(ManagementTab tab) =>
        tab is ManagementTab.Memory or ManagementTab.Humors or ManagementTab.Chorography or ManagementTab.Bellic
            or ManagementTab.Journal or ManagementTab.Purse or ManagementTab.Semblance;

    // ── Art/gear data helpers ─────────────────────────────────────

    private BodyArtData GetBodyArtDataFor(PartyMember member)
    {
        if (member.AnatomyType == AnatomyType.Human) return _humanArtData;
        // Keyed by the art folder: a beast and a reptile are drawn from different grids.
        if (!_creatureArtData.TryGetValue(member.Species.ArtFolderPath, out var art))
            _creatureArtData[member.Species.ArtFolderPath] = art = BodyArtData.Load(
                member.Species.ArtFolderPath,
                AnatomyFactoryRegistry.GetFactory(member.AnatomyType).GetZoneToBodyPartMapping());
        return art;
    }

    private GearAnchorData GetGearDataFor(PartyMember member)
    {
        if (member.AnatomyType == AnatomyType.Human) return _humanGearData;
        if (!_creatureGearData.TryGetValue(member.Species.ArtFolderPath, out var gear))
            _creatureGearData[member.Species.ArtFolderPath] = gear = GearAnchorData.Load(member.Species.ArtFolderPath);
        return gear;
    }

    /// <summary>Apply art/gear data and auto-center the art for <paramref name="member"/>.</summary>
    private void SwapMemberArt(PartyMember member)
    {
        var artData  = GetBodyArtDataFor(member);
        var gearData = GetGearDataFor(member);
        // Horizontal centering: middle panel is SepCol+1 … PanelX-2
        int leftBoundary = SepCol + 1;
        int available    = BodyArtViewer.PanelX - 2 - leftBoundary + 1;
        int artOffsetX   = artData.Width <= available
            ? leftBoundary + (available - artData.Width) / 2
            : leftBoundary;
        // Vertical centering
        int artOffsetY = Math.Max(0, (_terminal.Height - artData.Height) / 2);
        _bodyViewer.ArtOffsetX = artOffsetX;
        _bodyViewer.ArtOffsetY = artOffsetY;
        _bodyViewer.SwapSubjectWithArt(member, artData);
        _inventoryMenu.SwapGearData(gearData);
    }

    // ── Party helpers ────────────────────────────────────────────

    /// <summary>Total party size: protagonist + companions.</summary>
    private int PartyCount => 1 + _protagonist.CompanionParty.Count;

    /// <summary>Display name for a slot index (0 = protagonist, 1+ = companions).</summary>
    private string GetCharacterName(int index) =>
        index == 0 ? _protagonist.DisplayName : _protagonist.CompanionParty[index - 1].DisplayName;

    /// <summary>Whether slot index belongs to the protagonist.</summary>
    private bool IsProtagonistSlot(int index) => index == 0;

    /// <summary>Get the <see cref="PartyMember"/> for a slot index.</summary>
    private PartyMember GetPartyMember(int index) =>
        index == 0 ? _protagonist : _protagonist.CompanionParty[index - 1];

    // ═══════════════════════════════════════════════════════════════
    // Public API
    // ═══════════════════════════════════════════════════════════════

    /// <summary>Full render of the management screen.</summary>
    public void Render()
    {
        _terminal.Fill(' ', Config.Colors.Black, Config.Colors.Black);
        _terminal.Visible = true;

        // The blood runs on the Anatomy tab only (the inventory draws the same viewer, dimmed).
        _bodyViewer.ShowVessels = _activeTab == ManagementTab.Anatomy;

        // Body art (only on Anatomy tab)
        if (_activeTab == ManagementTab.Anatomy)
        {
            _bodyViewer.ShowWounds = true;
            _bodyViewer.ShowAge    = true;
            _bodyViewer.RenderBodyArt();
        }
        else if (!OwnsWholeScreen(_activeTab))
        {
            _bodyViewer.ShowWounds = false;
            _bodyViewer.ShowAge    = false;
            // Draw separator on non-anatomy, non-memory, non-humors, non-maps tabs
            int sepX = BodyArtViewer.PanelX - 1;
            for (int y = 0; y < 100; y++)
                _terminal.SetCell(sepX, y, '│', Config.Colors.DarkGray35, Config.Colors.Black);
        }

        // Right panel
        if (!OwnsWholeScreen(_activeTab))
            RenderPanelHeader();

        switch (_activeTab)
        {
            case ManagementTab.Anatomy:
                RenderAnatomyIdentity();
                int lastRow = _bodyViewer.RenderOrganStats();
                int descRow = _bodyViewer.RenderHoveredOrganDescription(lastRow);
                _bodyViewer.RenderHoveredDetail(descRow);
                _bodyViewer.RenderHoveredRegionDetail(lastRow);
                break;
            case ManagementTab.Inventory:
                var invMember = GetPartyMember(_selectedCharacterIndex);
                _inventoryMenu.SwapGearData(GetGearDataFor(invMember));
                _inventoryMenu.Render(invMember);
                break;
            case ManagementTab.Journal:
                _journalMenu.Render(_protagonist);
                break;
            case ManagementTab.Purse:
                _purseMenu.Render(_protagonist.Party);
                break;
            case ManagementTab.Memory:
                _memoryPanel.Render(GetPartyMember(_selectedCharacterIndex));
                break;
            case ManagementTab.Humors:
                _humorMenu.Render(GetPartyMember(_selectedCharacterIndex));
                break;
            case ManagementTab.Chorography:
                _mapsPanel.Render(_protagonist);
                break;
            case ManagementTab.Bellic:
                _bellicMenu.Render(GetPartyMember(_selectedCharacterIndex));
                break;
            case ManagementTab.Semblance:
                _semblanceMenu.Render(GetPartyMember(_selectedCharacterIndex));
                break;
        }

        // Left panel (rendered AFTER all tab content so it overlays cleanly)
        RenderLeftPanel();

        if (!OwnsWholeScreen(_activeTab))
            RenderFooter();

        // Edge rules against the sphere, drawn last so no tab content overwrites them
        _terminal.DrawSideRails();
    }

    /// <summary>Whether the heart drawn on the Anatomy tab began a beat since the last ask (its sound is the caller's).</summary>
    public bool TakeHeartbeat() => _activeTab == ManagementTab.Anatomy && _bodyViewer.TakeHeartbeat();

    /// <summary>Called every frame for animations.</summary>
    public void Update(bool buttonDown = false)
    {
        if (_activeTab == ManagementTab.Anatomy) _bodyViewer.AnimateVessels();
        if (_activeTab == ManagementTab.Humors) _humorMenu.Animate();

        if (_activeTab == ManagementTab.Anatomy && _bodyViewer.UpdateBlink())
        {
            _bodyViewer.ShowWounds = true;
            _bodyViewer.RenderBodyArt();
            RenderAnatomyIdentity();
            int lastRow = _bodyViewer.RenderOrganStats();
            int descRow = _bodyViewer.RenderHoveredOrganDescription(lastRow);
            _bodyViewer.RenderHoveredDetail(descRow);
            _bodyViewer.RenderHoveredRegionDetail(lastRow);
            // Re-render left panel on top after art redraw
            RenderLeftPanel();
            // …which owns column 0, so the rails go back on top of it
            _terminal.DrawSideRails();
        }

        if (_activeTab == ManagementTab.Inventory && _inventoryMenu.Update())
            Render();

        // The face is drawn off the main thread; the tab is drawn again on each frame of its making and once it is done.
        // It is asked for every frame the tab is open, done or not: a face no screen asks for is forgotten, and drawn
        // afresh the next time the tab is opened.
        if (_activeTab == ManagementTab.Semblance
            && Cathedral.Game.AreaArt.PortraitPictures.Show(GetPartyMember(_selectedCharacterIndex)) is var face
            && !_semblanceMenu.PortraitShown && face.Version != _semblanceMenu.ShownVersion)
            Render();

        // The map's selected icon blinks, and a press kept on its pan pad keeps it moving.
        if (_activeTab == ManagementTab.Chorography && (_mapsPanel.UpdateBlink() | _mapsPanel.Hold(buttonDown)))
            Render();
    }

    /// <summary>
    /// Handle mouse hover at terminal coordinates.
    /// Returns true when the cursor just entered a new interactive (highlighted) element — caller should play a tick sound.
    /// </summary>
    public bool OnMouseMove(int x, int y)
    {
        bool changed = false;
        bool tick = false;

        // Check view tab rows in sidebar
        int newTabHover = GetTabAtPosition(x, y);
        if (newTabHover != _hoveredTabIndex)
        {
            _hoveredTabIndex = newTabHover;
            changed = true;
            // A greyed tab cannot be opened: it does not tick either.
            if (newTabHover >= 0 && newTabHover < AllTabs.Length && AllTabs[newTabHover].Enabled) tick = true;
        }

        // Check character rows in sidebar
        int newCharHover = GetCharacterAtPosition(x, y);
        if (newCharHover != _hoveredCharIndex)
        {
            _hoveredCharIndex = newCharHover;
            changed = true;
            if (newCharHover >= 0) tick = true;
        }

        // Check back button
        bool newBackHovered = IsOnBackButton(x, y);
        if (newBackHovered != _backHovered)
        {
            _backHovered = newBackHovered;
            changed = true;
            if (newBackHovered) tick = true;
        }

        // Delegate to content-area sub-renderers; tick when entering an interactive element
        if (_activeTab == ManagementTab.Anatomy)
        {
            if (_bodyViewer.ProcessHover(x, y))
            {
                changed = true;
                if (_bodyViewer.HoveredOrganPartName != null || _bodyViewer.HoveredBodyPartId != null)
                    tick = true;
            }
        }
        else if (_activeTab == ManagementTab.Memory)
        {
            if (_memoryPanel.ProcessHover(x, y))
            {
                changed = true;
                if (_memoryPanel.IsHovering) tick = true;
            }
        }
        else if (_activeTab == ManagementTab.Humors)
        {
            if (_humorMenu.ProcessHover(x, y))
            {
                changed = true;
                if (_humorMenu.IsHovering) tick = true;
            }
        }
        else if (_activeTab == ManagementTab.Inventory)
        {
            if (_inventoryMenu.ProcessHover(x, y))
            {
                changed = true;
                if (_inventoryMenu.IsHovering) tick = true;
            }
        }
        else if (_activeTab == ManagementTab.Bellic)
        {
            if (_bellicMenu.ProcessHover(x, y))
            {
                changed = true;
                if (_bellicMenu.IsHovering) tick = true;
            }
        }
        else if (_activeTab == ManagementTab.Chorography)
        {
            if (_mapsPanel.ProcessHover(x, y))
            {
                changed = true;
                if (_mapsPanel.IsHovering) tick = true;
            }
        }

        if (changed)
            Render();

        return tick;
    }

    /// <summary>Handle left click at terminal coordinates.</summary>
    /// <summary>
    /// Selects a tab by name for <c>--cli</c>, which cannot click the tab strip. Returns false for
    /// an unknown or disabled tab. Mirrors the click path in <see cref="OnMouseClick"/>, including
    /// the maps porthole handover, so a scripted switch behaves like a real one.
    /// </summary>
    public bool CliSelectTab(string tabName)
    {
        // TabDefinition is a record struct, so FirstOrDefault yields default() rather than null on
        // a miss — index first and check the index, or an unknown name silently selects Anatomy.
        int idx = Array.FindIndex(AllTabs,
            t => string.Equals(t.Label, tabName, StringComparison.OrdinalIgnoreCase));
        if (idx < 0) return false;

        return ActivateTab(idx);
    }

    /// <summary>
    /// The tab a key opens — its label's first letter (<see cref="CheckShortcuts"/> keeps them
    /// unique) — or null. Static, because the key opens the screen too, from any phase that allows it.
    /// </summary>
    public static string? TabForKey(OpenTK.Windowing.GraphicsLibraryFramework.Keys key)
    {
        if (key < OpenTK.Windowing.GraphicsLibraryFramework.Keys.A || key > OpenTK.Windowing.GraphicsLibraryFramework.Keys.Z)
            return null;
        char letter = (char)('A' + (key - OpenTK.Windowing.GraphicsLibraryFramework.Keys.A));
        int idx = Array.FindIndex(AllTabs, t => char.ToUpperInvariant(t.Label[0]) == letter);
        return idx >= 0 && AllTabs[idx].Enabled ? AllTabs[idx].Label : null;
    }

    /// <summary>
    /// A key on this screen: a tab's letter opens it, and the arrows pan the Chorography tab's map
    /// (the camera leaves them alone while the screen is up). True when the key opened a tab — the
    /// host's cue for the click sound.
    /// </summary>
    public bool OnKeyDown(OpenTK.Windowing.GraphicsLibraryFramework.Keys key)
    {
        if (_activeTab == ManagementTab.Chorography && _mapsPanel.PanMap(key))
        {
            Render();
            return false;
        }
        if (_activeTab == ManagementTab.Journal
            && key is OpenTK.Windowing.GraphicsLibraryFramework.Keys.PageUp or OpenTK.Windowing.GraphicsLibraryFramework.Keys.PageDown)
        {
            if (key == OpenTK.Windowing.GraphicsLibraryFramework.Keys.PageUp ? _journalMenu.PageUp() : _journalMenu.PageDown())
                Render();
            return false;
        }
        int idx = TabForKey(key) is { } label ? Array.FindIndex(AllTabs, t => t.Label == label) : -1;
        return idx >= 0 && AllTabs[idx].Tab != _activeTab && ActivateTab(idx);
    }

    /// <summary>
    /// Opens tab <paramref name="idx"/>: the one path behind a click on its row, its key and
    /// <c>--cli</c>'s <c>manage</c>, including the maps porthole handover. False for a disabled tab.
    /// </summary>
    private bool ActivateTab(int idx)
    {
        var tabDef = AllTabs[idx];
        if (!tabDef.Enabled) return false;

        var previousTab = _activeTab;
        _activeTab = tabDef.Tab;

        // The Chorography tab owns a transparent minimap porthole + a focused world camera.
        if (previousTab == ManagementTab.Chorography && _activeTab != ManagementTab.Chorography)
            CloseMapsTab();
        if (_activeTab == ManagementTab.Chorography && previousTab != ManagementTab.Chorography)
            _mapsPanel.OnActivated(_protagonist);
        // The journal opens at its newest entry, every time.
        if (_activeTab == ManagementTab.Journal && previousTab != ManagementTab.Journal)
            _journalMenu.ScrollToNewest();

        if (!IsCharacterVisibleForTab(_selectedCharacterIndex, _activeTab))
            _selectedCharacterIndex = 0;

        // Always re-sync art/gear to whoever is now selected (handles the case where
        // _selectedCharacterIndex was reset to 0 above, or the tab just became visible).
        SwapMemberArt(GetPartyMember(_selectedCharacterIndex));

        if (_activeTab != ManagementTab.Anatomy)
            _bodyViewer.ClearHover();
        if (_activeTab != ManagementTab.Memory)
            _memoryPanel.ClearHover();
        if (_activeTab != ManagementTab.Humors)
            _humorMenu.ClearHover();
        if (_activeTab != ManagementTab.Inventory)
            _inventoryMenu.ClearHover();
        if (_activeTab != ManagementTab.Chorography)
            _mapsPanel.ClearHover();
        if (_activeTab != ManagementTab.Bellic)
            _bellicMenu.ClearHover();

        Render();
        return true;
    }

    /// <summary>Whether the Semblance tab is up with the face still being drawn: `wait` outlasts it.</summary>
    public bool CliFacePending => _activeTab == ManagementTab.Semblance && !_semblanceMenu.PortraitShown;

    /// <summary>What <c>inspect semblance</c> reads: the Semblance tab's lines, or null off that tab.</summary>
    public IEnumerable<string>? CliSemblanceLines() =>
        _activeTab == ManagementTab.Semblance ? _semblanceMenu.CliLines(GetPartyMember(_selectedCharacterIndex)) : null;

    /// <summary>The tab labels a <c>--cli</c> script may pass to <see cref="CliSelectTab"/>.</summary>
    public IReadOnlyList<string> CliTabNames =>
        AllTabs.Where(t => t.Enabled).Select(t => t.Label).ToList();

    /// <summary>Selects a carried item by name on the Inventory tab, so its info panel can be read.</summary>
    public bool CliSelectItem(string itemName)
    {
        if (!CliSelectTab("Inventory")) return false;
        if (!_inventoryMenu.CliSelectItem(itemName)) return false;
        Render();
        return true;
    }

    /// <summary>Selects a held modus mentis by id on the Memory tab, so its detail box can be read.</summary>
    public bool CliSelectModusMentis(string modusMentisId)
    {
        if (!CliSelectTab("Memory")) return false;
        Render();
        if (!_memoryPanel.CliSelectModusMentis(modusMentisId)) return false;
        Render();
        return true;
    }

    /// <summary>The cell of a Memory-tab detail button, for <c>--cli</c>; null when it is not drawn.</summary>
    public (int X, int Y, bool Enabled)? CliMemoryButtonCell(string id)
        => _activeTab == ManagementTab.Memory ? _memoryPanel.CliButtonCell(id) : null;

    /// <summary>Expands a skill on the Bellic tab by name, for <c>--cli</c>.</summary>
    public bool CliSelectBellicSkill(string skillName)
    {
        if (!CliSelectTab("Bellic")) return false;
        if (!_bellicMenu.CliSelectSkill(GetPartyMember(_selectedCharacterIndex), skillName)) return false;
        Render();
        return true;
    }

    /// <summary>
    /// Selects a party member by name (or by slot, 0 being the protagonist) for <c>--cli</c> — the
    /// same as clicking their row in P A R T Y. False when nobody matches or the tab hides them.
    /// </summary>
    public bool CliSelectMember(string who)
    {
        int idx = int.TryParse(who, out int n) ? n
                : Enumerable.Range(0, PartyCount).FirstOrDefault(i =>
                      GetCharacterName(i).Contains(who, StringComparison.OrdinalIgnoreCase), -1);
        if (idx < 0 || idx >= PartyCount || !IsCharacterVisibleForTab(idx, _activeTab)) return false;
        _selectedCharacterIndex = idx;
        SwapMemberArt(GetPartyMember(idx));
        Render();
        return true;
    }

    /// <summary>Everything the selected character is carrying, for <c>--cli</c> discovery.</summary>
    public IReadOnlyList<string> CliCarriedItemNames => _inventoryMenu.CliCarriedItemNames;

    /// <summary>
    /// Handle left click at terminal coordinates. <b>Returns true when the click actually landed on
    /// something</b> — the caller plays its click sound on that, not on every press.
    ///
    /// <para>The management screen is mostly art and read-only text, so a click anywhere in it used
    /// to sound exactly like pressing a button. Reporting the hit here rather than re-hit-testing at
    /// the call site keeps one answer: this method already knows what it did.</para>
    /// </summary>
    public bool OnMouseClick(int x, int y)
    {
        // Back button
        if (IsOnBackButton(x, y))
        {
            if (_activeTab == ManagementTab.Chorography)
                CloseMapsTab();
            OnBack?.Invoke();
            return true;
        }

        // View tab click
        int tabIdx = GetTabAtPosition(x, y);
        if (tabIdx >= 0 && tabIdx < AllTabs.Length && ActivateTab(tabIdx))
            return true;

        // Character tab click
        int charIdx = GetCharacterAtPosition(x, y);
        if (charIdx >= 0 && charIdx < PartyCount)
        {
            if (IsCharacterVisibleForTab(charIdx, _activeTab))
            {
                _selectedCharacterIndex = charIdx;
                // Swap art, gear, and offsets whenever the active party member changes
                SwapMemberArt(GetPartyMember(charIdx));
                // Memory panel re-renders automatically via Render() with GetPartyMember(_selectedCharacterIndex)
                Render();
                return true;
            }
        }

        // Content-area clicks. Each panel's ProcessClick already reports whether it consumed the
        // press, which is exactly the answer this method owes its caller.
        if (_activeTab == ManagementTab.Memory && _memoryPanel.ProcessClick(x, y))
        {
            Render();
            return true;
        }

        if (_activeTab == ManagementTab.Inventory && _inventoryMenu.ProcessClick(x, y))
        {
            Render();
            return true;
        }

        // Bellic: a skill row expands into the panel below
        if (_activeTab == ManagementTab.Bellic && _bellicMenu.ProcessClick(x, y))
        {
            Render();
            return true;
        }

        // Chorography tab: a lock, a map, an icon or the pad
        if (_activeTab == ManagementTab.Chorography && _mapsPanel.ProcessClick(x, y, _protagonist))
        {
            // No sound of its own: returning true is what plays the click (the controller), and this
            // played a second one on top of it.
            Render();
            return true;
        }

        return false;
    }

    /// <summary>The mouse wheel: the Journal tab scrolls (wheel up reads back). Other tabs ignore it.</summary>
    public void OnMouseWheel(float delta)
    {
        if (_activeTab != ManagementTab.Journal) return;
        if (_journalMenu.Scroll((int)Math.Round(delta * 3))) Render();
    }

    /// <summary>Scrolls the Journal tab for <c>--cli</c>: lines (positive reads back), or a page.</summary>
    public bool CliScrollJournal(string how)
    {
        if (_activeTab != ManagementTab.Journal) return false;
        bool moved = how switch
        {
            "pageup"   => _journalMenu.PageUp(),
            "pagedown" => _journalMenu.PageDown(),
            "newest"   => Reset(),
            _          => int.TryParse(how, out int n) && _journalMenu.Scroll(n),
        };
        Render();
        return true;

        bool Reset() { _journalMenu.ScrollToNewest(); return true; }
    }

    /// <summary>Handle right click (no special behavior in management mode).</summary>
    public void OnRightClick(int x, int y)
    {
        // Read-only mode — no score modification
    }

    /// <summary>
    /// Handle mouse-up (completes drag operations in the Inventory tab).
    /// Returns true when the release dropped a dragged item, so the caller can sound it.
    /// </summary>
    public bool OnMouseUp(int x, int y)
    {
        if (_activeTab != ManagementTab.Inventory) return false;
        bool dropped = _inventoryMenu.IsDragging;
        if (_inventoryMenu.ProcessMouseUp(x, y))
            Render();
        return dropped;
    }

    // ═══════════════════════════════════════════════════════════════
    // Left panel: full-height vertical pane
    // ═══════════════════════════════════════════════════════════════

    /// <summary>
    /// Renders the entire left panel: background fill, separator line,
    /// menu section at top, party section near bottom, back button at bottom.
    /// </summary>
    private void RenderLeftPanel()
    {
        _tabHitRows.Clear();
        _charHitRows.Clear();

        // ─── Background fill ─────────────────────────────────────
        for (int y = 0; y < 100; y++)
            for (int x = PanelLeft; x < PanelLeft + PanelLeftW; x++)
                _terminal.SetCell(x, y, ' ', Config.Colors.Black, PanelBg);

        // ─── Vertical separator line ─────────────────────────────
        for (int y = 0; y < 100; y++)
            _terminal.SetCell(SepCol, y, '│', Config.Colors.DarkGray35, Config.Colors.Black);

        // ─── Menu section (top) ──────────────────────────────────
        RenderMenuSection();

        // ─── Party section (bottom, always visible) ──────────────
        RenderPartySection();

        // ─── Back button (very bottom) ───────────────────────────
        RenderBackButton();
    }

    private void RenderMenuSection()
    {
        // Section title
        string title = "M E N U";
        int titleX = ContentX + (ContentW - title.Length) / 2;
        _terminal.Text(titleX, MenuTitleRow, title, Config.Colors.DarkYellowGrey, PanelBg);

        // Thin divider
        for (int tx = ContentX; tx < ContentX + ContentW; tx++)
            _terminal.SetCell(tx, MenuDividerRow, '─', Config.Colors.DarkGray35, PanelBg);

        // Tab items
        for (int i = 0; i < AllTabs.Length; i++)
        {
            int row = MenuFirstItemRow + i;
            var tab = AllTabs[i];
            bool isActive = tab.Tab == _activeTab;
            bool isHovered = i == _hoveredTabIndex;

            Vector4 textColor;
            Vector4 bgColor;
            if (!tab.Enabled)
            {
                textColor = Config.Colors.DarkGray35;
                bgColor = PanelBg;
            }
            else if (isActive)
            {
                textColor = Config.Colors.BrightYellow;
                bgColor = new Vector4(0.10f, 0.09f, 0.02f, 1.0f);
            }
            else if (isHovered)
            {
                textColor = Config.Colors.MediumYellow;
                bgColor = new Vector4(0.07f, 0.06f, 0.01f, 1.0f);
            }
            else
            {
                textColor = Config.Colors.MediumGray60;
                bgColor = PanelBg;
            }

            // Fill row background across inner panel
            for (int tx = PanelLeft; tx < PanelLeft + PanelLeftW; tx++)
                _terminal.SetCell(tx, row, ' ', textColor, bgColor);

            string marker = isActive ? "▸ " : "  ";
            string label = marker + tab.Label;
            _terminal.Text(ContentX, row, label, textColor, bgColor);
            // The first letter is the tab's key, drawn inverted.
            _terminal.SetCell(ContentX + marker.Length, row, tab.Label[0], bgColor, textColor);

            _tabHitRows.Add((row, i));
        }
    }

    private void RenderPartySection()
    {
        // Build the visible character list for this tab
        var visibleIndices = new List<int>();
        for (int i = 0; i < PartyCount; i++)
            if (IsCharacterVisibleForTab(i, _activeTab))
                visibleIndices.Add(i);

        // Bottom-anchor the block just above BACK so it never overlaps, whatever the party
        // size. Items end one row above BACK; the divider/title sit above (with a blank gap
        // between divider and the first item, matching the menu section's spacing).
        int lastItemRow  = BackRow - 2;
        int firstItemRow = lastItemRow - Math.Max(0, visibleIndices.Count - 1);
        int dividerRow   = firstItemRow - 2;
        int titleRow     = dividerRow - 1;

        // Section title
        string title = "P A R T Y";
        int titleX = ContentX + (ContentW - title.Length) / 2;
        _terminal.Text(titleX, titleRow, title, Config.Colors.DarkYellowGrey, PanelBg);

        // Thin divider
        for (int tx = ContentX; tx < ContentX + ContentW; tx++)
            _terminal.SetCell(tx, dividerRow, '─', Config.Colors.DarkGray35, PanelBg);

        // Character items
        for (int vi = 0; vi < visibleIndices.Count; vi++)
        {
            int charIdx = visibleIndices[vi];
            int row = firstItemRow + vi;
            bool isSelected = charIdx == _selectedCharacterIndex;
            bool isHovered = charIdx == _hoveredCharIndex;

            Vector4 textColor;
            Vector4 bgColor;
            if (isSelected)
            {
                textColor = Config.Colors.BrightYellow;
                bgColor = new Vector4(0.10f, 0.09f, 0.02f, 1.0f);
            }
            else if (isHovered)
            {
                textColor = Config.Colors.MediumYellow;
                bgColor = new Vector4(0.07f, 0.06f, 0.01f, 1.0f);
            }
            else
            {
                textColor = Config.Colors.MediumGray60;
                bgColor = PanelBg;
            }

            // Fill row background
            for (int tx = PanelLeft; tx < PanelLeft + PanelLeftW; tx++)
                _terminal.SetCell(tx, row, ' ', textColor, bgColor);

            string marker = isSelected ? "◆ " : "  ";
            string label = marker + GetCharacterName(charIdx);
            if (label.Length > ContentW)
                label = label[..ContentW];
            _terminal.Text(ContentX, row, label, textColor, bgColor);

            _charHitRows.Add((row, charIdx));
        }
    }

    private void RenderBackButton()
    {
        Vector4 textColor = _backHovered ? Config.Colors.BrightYellow : Config.Colors.MediumGray60;
        Vector4 bgColor = _backHovered ? new Vector4(0.10f, 0.09f, 0.02f, 1.0f) : PanelBg;

        // Fill row
        for (int tx = PanelLeft; tx < PanelLeft + PanelLeftW; tx++)
            _terminal.SetCell(tx, BackRow, ' ', textColor, bgColor);

        string label = "← BACK";
        int labelX = ContentX + (ContentW - label.Length) / 2;
        _terminal.Text(labelX, BackRow, label, textColor, bgColor);
    }

    // ═══════════════════════════════════════════════════════════════
    // Right panel
    // ═══════════════════════════════════════════════════════════════

    private void RenderPanelHeader()
    {
        string title = _activeTab switch
        {
            ManagementTab.Anatomy   => "A N A T O M Y  /  O R G A N S",
            ManagementTab.Inventory => "I N V E N T O R Y",
            ManagementTab.Journal   => "J O U R N A L",
            ManagementTab.Memory    => "",  // memory panel renders its own full-width title
            ManagementTab.Humors    => "",  // humor menu renders its own full-width title
            _                       => ""
        };

        _terminal.Text(BodyArtViewer.PanelContentX, RightTitleRow, title, Config.Colors.BrightYellow, Config.Colors.Black);
        _terminal.Text(BodyArtViewer.PanelContentX, RightSepRow, "──────────────────────────────", Config.Colors.DarkGray35, Config.Colors.Black);
    }

    /// <summary>
    /// The two identity lines heading the Anatomy tab: which anatomy this body is built on, and which
    /// species it belongs to. Both matter to read the panel below — a beast's regions are muzzle and
    /// limbs where a human's are visage, upper and lower limbs, and the species is what sets the organ
    /// ceilings the bars are drawn against. A wolf and a cat share an anatomy and differ in nothing
    /// else the panel shows, so neither line alone identifies a companion.
    /// </summary>
    private void RenderAnatomyIdentity()
    {
        var member = GetPartyMember(_selectedCharacterIndex);

        void Line(int row, string label, string value)
        {
            _terminal.Text(BodyArtViewer.PanelContentX, row, label,
                Config.Colors.DarkGray35, Config.Colors.Black);
            _terminal.Text(BodyArtViewer.PanelContentX + IdentityValueX, row, value,
                Config.Colors.LightGray75, Config.Colors.Black);
        }

        Line(ContentStartRow,     "Anatomy", member.AnatomyType.ToString());
        Line(ContentStartRow + 1, "Species", member.People?.Name ?? member.Species.DisplayName);
    }

    /// <summary>Column, relative to the panel's content edge, the identity values line up on.</summary>
    private const int IdentityValueX = 10;

    private void RenderInventoryPlaceholder()
    {
        int row = ContentStartRow;
        _terminal.Text(BodyArtViewer.PanelContentX, row, "No items yet.", Config.Colors.DarkGray35, Config.Colors.Black);
        row += 2;
        _terminal.Text(BodyArtViewer.PanelContentX, row, "Items collected during your", Config.Colors.DarkGray35, Config.Colors.Black);
        row++;
        _terminal.Text(BodyArtViewer.PanelContentX, row, "journey will appear here.", Config.Colors.DarkGray35, Config.Colors.Black);
    }

    // ═══════════════════════════════════════════════════════════════
    // Footer (right panel)
    // ═══════════════════════════════════════════════════════════════

    private void RenderFooter()
    {
        _terminal.Text(BodyArtViewer.PanelContentX, FooterSepRow, "──────────────────────────────", Config.Colors.DarkGray35, Config.Colors.Black);

        if (_activeTab == ManagementTab.Anatomy)
        {
            int totalScore = _bodyViewer.GetTotalScore();
            string pointsText = $"Total Points: {totalScore}";
            _terminal.Text(BodyArtViewer.PanelContentX, FooterSepRow + 2, pointsText, Config.Colors.LightGray75, Config.Colors.Black);
        }
    }

    // ═══════════════════════════════════════════════════════════════
    // Hit testing
    // ═══════════════════════════════════════════════════════════════

    /// <summary>
    /// What a click at (x, y) would press — <c>tab:inventory</c>, <c>back</c> — or null. For
    /// <c>--record</c>, which aims its pointer at a control by asking this screen's own hit-test.
    /// </summary>
    public string? CliControlIdAt(int x, int y)
    {
        if (IsOnBackButton(x, y)) return "back";
        int tab = GetTabAtPosition(x, y);
        return tab >= 0 && tab < AllTabs.Length && AllTabs[tab].Enabled ? $"tab:{AllTabs[tab].Label.ToLowerInvariant()}" : null;
    }

    private int GetTabAtPosition(int x, int y)
    {
        if (x < PanelLeft || x >= PanelLeft + PanelLeftW) return -1;
        foreach (var (row, idx) in _tabHitRows)
        {
            if (y == row) return idx;
        }
        return -1;
    }

    private int GetCharacterAtPosition(int x, int y)
    {
        if (x < PanelLeft || x >= PanelLeft + PanelLeftW) return -1;
        foreach (var (row, idx) in _charHitRows)
        {
            if (y == row) return idx;
        }
        return -1;
    }

    private bool IsOnBackButton(int x, int y)
    {
        return y == BackRow && x >= PanelLeft && x < PanelLeft + PanelLeftW;
    }

    /// <summary>
    /// Returns true when a character slot is visible for the given tab.
    /// Journal is protagonist-only; all other tabs show the full party.
    /// </summary>
    private bool IsCharacterVisibleForTab(int characterIndex, ManagementTab tab)
    {
        if (characterIndex < 0 || characterIndex >= PartyCount) return false;
        foreach (var tabDef in AllTabs)
            if (tabDef.Tab == tab)
                return tabDef.AllCharacters || IsProtagonistSlot(characterIndex);
        return false;
    }

    // ═══════════════════════════════════════════════════════════════
    // Data types
    // ═══════════════════════════════════════════════════════════════

    private record struct TabDefinition(string Label, ManagementTab Tab, bool AllCharacters)
    {
        public bool Enabled => true;
    }
}
