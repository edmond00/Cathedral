// LocationMap.cs — the map of a location: every area as a card, every section as a panel round its
// areas, every way between them as a routed line. The narration is played on it; the Chorography
// tab shows it too.
using System;
using System.Collections.Generic;
using System.Linq;
using OpenTK.Mathematics;
using Cathedral.Terminal;
using Cathedral.Game.Narrative;
using Cathedral.Game.Narrative.Tree;
using Cathedral.Game.Scene;
using Cathedral.Game.Scene.Building;

namespace Cathedral.Game;

/// <summary>
/// The map of a scene.
///
/// <para><b>What it draws.</b> An <see cref="Area"/> is a card (its name on a band coloured by whose
/// ground it is), a <see cref="Section"/> is a tinted, framed panel round its areas with its name on a
/// tab. A <b>solid</b> line is an <see cref="Scene.Scene.AreaGraph"/> edge — the areas are neighbours
/// and <c>move</c> walks it. A <b>dashed</b> line is a <see cref="ConnectorPointOfInterest"/> — a
/// door, a stair, a path, a cliff — with a letter on it naming which. A landscape (a one-way view from
/// a roof or a crown) is drawn only when it touches the area stood in, whose card is yellow.</para>
///
/// <para><b>Two users, two pitches.</b> The Chorography tab's map is the compact one, with a row of
/// detail under each name and its routines' icons. The narration's
/// (<see cref="Narration"/>) leaves that row and the ground under every card to whoever draws over it
/// (<see cref="IMapOverlay"/>): the symbols of what stands in the area, the party's tokens and the
/// thought trees hanging under the card, for which its rows are set further apart.</para>
///
/// <para><b>Lines are routed, not drawn.</b> Every line runs on the cell grid, horizontally and
/// vertically only, round the boxes, by a shortest-path search that charges for turns, for running
/// beside a box and for crossing another line. The lines leaving one area are one <i>net</i>: a later
/// line of the net may start from any cell an earlier one already uses, so the ways out of a square
/// leave as one trunk and split at a junction instead of running side by side. Lines of different
/// nets never share a cell except to cross straight over each other. Each cell's glyph is read from
/// which of its four sides the line uses, so corners, junctions and crossings follow by themselves.</para>
///
/// <para><b>Layout.</b> Greedy and deterministic, with no generator at all: areas are placed on a
/// grid within their section, each next to the neighbours already placed, and the sections are then
/// placed on a coarser grid the same way, by how many ways run between them. Nothing here is drawn
/// from <see cref="GameRng"/>, so showing the map changes no seeded run. It is laid out once per
/// scene and does not move while the scene lasts.</para>
///
/// <para><b>Panning.</b> The map is usually larger than the panel. The pad in the panel's top-right
/// corner moves the view a step at a time, and its centre puts the area stood in back in the middle;
/// the arrow keys move it too, in smaller steps.</para>
///
/// <para><b>No legend.</b> What a thing on the map is, is said where it is: the pointer over a card,
/// a line or a symbol puts a short label just above it (<see cref="LabelAt"/>, drawn by
/// <see cref="ShowLabel"/> in the mouse-following popup) — black on yellow for what a click acts on,
/// black on grey for what is only told.</para>
///
/// <para><b>Walks.</b> A move is shown walked: <see cref="Walk"/> turns the ways it took into cells,
/// and the narration draws the walker's glyph on them a step at a time.</para>
/// </summary>
public sealed class LocationMap
{
    /// <summary>
    /// The narration's map: the card's third row and the ground above each card are left to the
    /// <see cref="IMapOverlay"/>, and the rows of cards stand <see cref="TreeRoom"/> apart for the
    /// tree of thoughts that grows up from the card the member stands on.
    /// </summary>
    public bool Narration { get; init; }

    /// <summary>The location the map is of: what a card's picture is seeded from.</summary>
    public int LocationId { get; set; }

    /// <summary>
    /// The Chorography tab's map, whose visited cards carry the place's
    /// picture above the name, as the narration's do, each at the hour it was last seen
    /// (<see cref="Scene.Scene.SeenPeriods"/>) rather than the hour the map is drawn for.
    /// </summary>
    public bool Pictures { get; init; }

    /// <summary>
    /// The way (by <see cref="AreaVisits"/> key) whose whole line is drawn lit, from card to card:
    /// the one whose symbol the pointer is on, or whose line it is over. A long line is hard to
    /// follow by eye across a large map.
    /// </summary>
    public string? LitWay { get; set; }

    // The cells of the way lit at the last paint: an overlay's shade does not take them.
    private readonly HashSet<int> _litCells = new();

    /// <summary>
    /// The narration's card under the pointer that a click would walk to, or null: its frame and its
    /// name are drawn in the clickable gold, as every symbol a click acts on stands on a gold ground.
    /// The caller decides which card answers; the map only draws it.
    /// </summary>
    public Guid? HoverCard { get; set; }

    // The cells of the hovered card's frame and name band, kept out of the overlay's tint.
    private readonly HashSet<int> _hoverCells = new();
    private static readonly Vector4 HoverRule = Config.Colors.GoldYellow;
    private static readonly Vector4 HoverBand = new(0.300f, 0.225f, 0.030f, 1f);
    private static readonly Vector4 HoverName = Config.Colors.BrightYellow;

    /// <summary>
    /// The ground under everything drawn: the narration's translucent black by default, which lets the
    /// world show faintly through; a modal box over the world sets it opaque.
    /// </summary>
    public Vector4 Canvas { get; init; } = CanvasBg;

    /// <summary>
    /// A routine drawn on a card: a black letter on yellow, in the card's detail row, right-aligned.
    /// <paramref name="Tag"/> is whatever the caller wants back from <see cref="IconAt"/>; one not
    /// <paramref name="Enabled"/> is drawn grey.
    /// </summary>
    public readonly record struct MapIcon(Area Area, char Glyph, bool Enabled, object Tag);

    /// <summary>What the pointer is over, in a few words; <paramref name="Clickable"/> when a click acts on it.</summary>
    public readonly record struct HoverLabel(string Text, bool Clickable);

    // Box and spacing, in cells. An area is a card: two rows of name on a coloured band, one of
    // detail under it. The gaps leave a lane or two for lines between the margin a box keeps clear.
    private int BoxW => Narration ? 26 : 18;
    /// <summary>
    /// A card's rows. The narration's cards carry a picture of the place above the name
    /// (<see cref="StripRows"/>); every other map keeps the plain three.
    /// </summary>
    private int BoxH => PictureOnly ? PictureOnlyRows : 3 + StripRows;
    private int StripRows => PictureOnly ? PictureOnlyRows : Narration ? 9 : Pictures ? MenuStripRows : 0;
    /// <summary>A card that is all picture: 26 by 13, the picture's own two to one.</summary>
    private const int PictureOnlyRows = 13;

    /// <summary>
    /// The narration's cards are their picture and nothing else — no name band, no section panel
    /// round them. The childhood: a memory is no place, and its picture is the whole of it. Set
    /// before the first render: a card's height is part of the layout, which a change lays out again.
    /// </summary>
    public bool PictureOnly
    {
        get => _pictureOnly;
        set { if (_pictureOnly != value) { _pictureOnly = value; _laidOut = null; } }
    }
    private bool _pictureOnly;
    /// <summary>The picture's rows on a menu's card, 18 wide: about the scene's proportions.</summary>
    private const int MenuStripRows = 6;
    private int AreaPitchX => BoxW + (Narration ? 8 : 10);
    /// <summary>
    /// Rows left above a card of the narration's map for the tree growing from it. It was 9, and a
    /// tree of four or five observations had to be packed into the seven rows over the card, its
    /// branches a row apart and their links climbing side by side; the map pans, so room is cheap.
    /// It was 14 next, and a dozen observations with their thoughts still did not fit in the twelve
    /// rows over the card: what did not was forced in, icons standing on icons.
    /// </summary>
    internal const int TreeRoom = 20;
    private int AreaPitchY => BoxH + (Narration ? TreeRoom : 4);
    private int SectionPadX => Narration ? 2 : 4;
    private int SectionPadTop => Narration ? 2 : 3;
    private int SectionPadBottom => Narration ? 1 : 3;
    private int SectionGapX => Narration ? 4 : 8;
    private int SectionGapY => Narration ? 2 : 4;
    /// <summary>
    /// The empty room round the sections. A card that is all picture (<see cref="PictureOnly"/>)
    /// is pinned to the middle of the screen and its tree grows every way out of it, so there the
    /// canvas reaches past every edge of the screen: a map of one card is otherwise not much wider
    /// than the card, and a branch that outgrew it was cut short, its symbol off the canvas and its
    /// line ending on nothing.
    /// </summary>
    private int CanvasMargin => PictureOnly ? PictureOnlyMargin : 4;
    private const int PictureOnlyMargin = 40;
    private const int PanStepX = 12, PanStepY = 6;
    private const int KeyStepX = 4,  KeyStepY = 2;

    // Routing costs, in cells of length.
    private const float TurnCost = 3f, BesideBoxCost = 4f, CrossLineCost = 6f, CrossBorderCost = 2f;
    private const float SharedNetCost = 0.25f, RelaxedOverlapCost = 30f, PortOffCentreCost = 0.15f;

    // Directions: bit 1 << d is the side of a cell a line leaves by.
    private const int N = 0, E = 1, S = 2, W = 3;
    private static readonly int[] DX = { 0, 1, 0, -1 };
    private static readonly int[] DY = { -1, 0, 1, 0 };
    private const int Vertical = (1 << N) | (1 << S), Horizontal = (1 << E) | (1 << W);

    // Palette. A debug tool's own, so it lives here rather than in Config.
    //
    // Everything solid is a BACKGROUND colour, never a glyph: the game's cells are wider than its
    // glyphs, so a run of horizontal box-drawing characters shows a seam between every pair of cells
    // and a box border drawn with them reads as dashed. A cell's background fills it edge to edge.
    private static readonly Vector4 CanvasBg        = Config.NarrativeUI.BackgroundColor;
    //
    // A schema chalked on a blackboard: every fill is near black and only just lifted off the
    // canvas, so the light lines and text carry the drawing. The game's own scheme throughout —
    // yellow-grey for open ground, purple for interiors and private rooms, a warm grey for where you are.
    private static readonly Vector4 OutdoorFill     = new(0.026f, 0.024f, 0.018f, 1f);
    private static readonly Vector4 OutdoorFrame    = new(0.085f, 0.077f, 0.046f, 1f);
    private static readonly Vector4 OutdoorTab      = new(0.200f, 0.180f, 0.090f, 1f);
    private static readonly Vector4 OutdoorTitle    = Config.Colors.DarkYellowGrey;
    private static readonly Vector4 InteriorFill    = new(0.026f, 0.018f, 0.034f, 1f);
    private static readonly Vector4 InteriorFrame   = new(0.077f, 0.050f, 0.104f, 1f);
    private static readonly Vector4 InteriorTab     = new(0.180f, 0.115f, 0.240f, 1f);
    private static readonly Vector4 InteriorTitle   = Config.Colors.LightPurple;
    private static readonly Vector4 DarkText        = new(0.04f, 0.04f, 0.04f, 1f);
    private static readonly Vector4 BoxBand         = new(0.170f, 0.170f, 0.180f, 1f);
    private static readonly Vector4 BoxFill         = new(0.075f, 0.075f, 0.080f, 1f);
    private static readonly Vector4 BoxName         = Config.Colors.LightGray85;
    private static readonly Vector4 PrivateBand     = new(0.200f, 0.125f, 0.270f, 1f);
    private static readonly Vector4 PrivateFill     = new(0.080f, 0.050f, 0.105f, 1f);
    private static readonly Vector4 PrivateName     = Config.Colors.LightPurple;
    private static readonly Vector4 ProtectedBand   = new(0.185f, 0.155f, 0.215f, 1f);
    private static readonly Vector4 ProtectedFill   = new(0.078f, 0.066f, 0.090f, 1f);
    private static readonly Vector4 ProtectedName   = Config.Colors.LightGray85;
    // Where the party stands: a warm grey, lighter than any other card, and not the gold it was —
    // gold is what a click answers, and a gold card drowned the lit symbols standing on it.
    private static readonly Vector4 HereBand        = new(0.290f, 0.270f, 0.185f, 1f);
    private static readonly Vector4 HereFill        = new(0.110f, 0.102f, 0.070f, 1f);
    private static readonly Vector4 HereName        = Config.Colors.White;
    private static readonly Vector4 UnknownBand     = new(0.050f, 0.050f, 0.055f, 1f);
    private static readonly Vector4 UnknownFill     = new(0.025f, 0.025f, 0.030f, 1f);
    private const float SeenShade = 0.45f, UnknownShade = 0.3f;
    private static readonly Vector4 UnknownInk      = Config.Colors.DarkGray35;
    private static readonly Vector4 UnknownLine     = new(0.16f, 0.16f, 0.17f, 1f);
    private static readonly Vector4 SolidLine       = Config.Colors.LightGray85;
    private static readonly Vector4 DashedLine      = Config.Colors.GoldYellow;
    private static readonly Vector4 ViewLine        = Config.Colors.DarkGray40;
    private static readonly Vector4 LitLine         = Config.Colors.BrightYellow;
    // The narration's old map: roads one plane under the trees' ink, and a panel's thin rule.
    private static readonly Vector4 OldRoad         = new(0.400f, 0.360f, 0.240f, 1f);
    private static readonly Vector4 OldDoorRoad     = new(0.520f, 0.430f, 0.180f, 1f);
    private static readonly Vector4 OldViewRoad     = new(0.300f, 0.300f, 0.290f, 1f);
    private static readonly Vector4 OldUnknownRoad  = new(0.190f, 0.190f, 0.195f, 1f);
    private static readonly Vector4 OutdoorRule     = new(0.330f, 0.295f, 0.180f, 1f);
    private static readonly Vector4 CardRule        = new(0.300f, 0.285f, 0.230f, 1f);
    private static readonly Vector4 HereRule        = new(0.600f, 0.520f, 0.260f, 1f);
    private static readonly Vector4 InteriorRule    = new(0.290f, 0.210f, 0.350f, 1f);
    private static readonly Vector4 PartyInk        = Config.Colors.White;
    public  static readonly Vector4 IconOn          = Config.Colors.GoldYellow;
    private static readonly Vector4 IconOnAlt       = Config.Colors.MediumYellow;
    private static readonly Vector4 IconOff         = Config.Colors.DarkGray40;

    private enum PadArrow { None, Up, Down, Left, Right, Centre }

    /// <summary>What a cell is to the router, before any line is laid.</summary>
    private enum Cell : byte
    {
        Free,
        /// <summary>The ring round a box: passable, but a line there reads as touching the box.</summary>
        BesideBox,
        Box,
        /// <summary>A section's top or bottom edge: crossed vertically, never followed.</summary>
        HBorder,
        /// <summary>A section's side: crossed horizontally, never followed.</summary>
        VBorder,
        /// <summary>A section's corner or title: never entered.</summary>
        Hard,
    }

    /// <summary>One way between two areas, and how it was laid.</summary>
    private sealed class Link
    {
        public required Area From;
        public required Area To;
        public required bool Dashed;
        public required bool View;
        public required char Kind;
        /// <summary>What the way is recorded under once taken (<see cref="AreaVisits"/>).</summary>
        public required string Key;
        /// <summary>Cells this line laid where no line was before: where its letter may go.</summary>
        public readonly List<int> Fresh = new();
        /// <summary>
        /// The cells this line laid or joined. A branch's list starts where it left its net's trunk,
        /// so the way back to the source box is the net's, not the line's: walk it by <see cref="Net"/>.
        /// </summary>
        public readonly List<int> Cells = new();
        /// <summary>The net the line was laid in, or -1 when it could not be routed.</summary>
        public int Net = -1;
        /// <summary>
        /// Every line cell between the two cards, the trunk it shares included: what is lit when the
        /// way is known. <see cref="Cells"/> stops at the junction, and a way taken left the stretch
        /// back to its card dim.
        /// </summary>
        public List<int> Path = new();
        /// <summary>
        /// Where the way's symbol stands on the line (<see cref="PlaceSymbols"/>): none when the line
        /// has no stretch of its own to carry one, one on a short line, and on a long one a spot
        /// near each card it leaves, so the way is marked where it is looked at from.
        /// </summary>
        public readonly List<WaySpot> Spots = new();
        /// <summary>The cell of a connector's letter, beside a symbol on the same stretch; -1 for none.</summary>
        public int Letter = -1;
    }

    /// <summary>
    /// A cell a way's symbol stands on: whether the line runs down through it (what hangs from the
    /// symbol then goes beside it, and under it otherwise), whether that is drawn above the cell
    /// rather than below, and the card this spot is the near one of — null for the one spot of a
    /// short line, which serves both.
    /// </summary>
    public readonly record struct WaySpot(int X, int Y, bool Vertical, bool Up, Area? Near);

    /// <summary>
    /// One cell of a walk shown on the map: where the party is drawn, the area it counts as in (the
    /// one it left, until it reaches the next box), and which of the walk's ways it is on (-1 for the
    /// cell it starts from).
    /// </summary>
    public readonly record struct WalkStep(int X, int Y, Area Here, int Hop);

    // The icons as painted last, by canvas cell, for hit-testing.
    private readonly List<(int X, int Y, object Tag)> _iconCells = new();

    // What the last paint knew, for the pointer's label: each card's knowledge, the line on each
    // canvas cell (the best-known one through it) and each line's, where the party stood, and which
    // cards a click would choose.
    private readonly Dictionary<Area, Known> _paintedKnown = new();
    private readonly Dictionary<Link, Known> _paintedLinkKnown = new();
    private Link?[] _lineAt = Array.Empty<Link?>();

    // The canvas a paint fills, kept from one paint to the next and cleared at the start of each:
    // made afresh, arrays the size of the canvas were megabytes of garbage a second at ten paints
    // a second. What a paint returns is read before the next one starts.
    private char[] _paintGlyphs = Array.Empty<char>();
    private Vector4[] _paintFgs = Array.Empty<Vector4>(), _paintBgs = Array.Empty<Vector4>();
    private Known[] _paintKnown = Array.Empty<Known>();
    private Area? _paintedHere;

    // The half cells drawn over the map (MapCanvas.PutHalf): four to a canvas cell, in reading
    // order, and which canvas cells carry them. A write to a cell's own glyph takes them away, as a
    // write to a terminal cell takes the fine layer's mark away.
    private char[] _fineG = Array.Empty<char>();
    private Vector4[] _fineFg = Array.Empty<Vector4>();
    private Vector4[] _fineBg = Array.Empty<Vector4>();
    private bool[] _fineOn = Array.Empty<bool>();
    // The cells the ground's marks are on: anything else drawn there takes the mark away.
    private bool[] _groundOn = Array.Empty<bool>();
    private static readonly Vector4 NoGround = Config.Colors.Transparent;

    /// <summary>How much the party knows of an area or a way, which is how it is drawn.</summary>
    private enum Known
    {
        /// <summary>Never near it: a dark card reading ???, a dark plain line, a ? for a connector.</summary>
        Unknown,
        /// <summary>A way taken in by an observation, never gone by: dimmed, but lettered. An area is
        /// never in this state: it is stood in or unknown.</summary>
        Seen,
        /// <summary>Stood in, or gone by: drawn in full.</summary>
        Visited,
    }

    /// <summary>
    /// The routing grid: what each cell is, and which nets' lines pass through it with which sides.
    /// At most two nets share a cell, and then only crossing straight over each other.
    /// </summary>
    private sealed class RouteGrid
    {
        public readonly int W, H;
        public readonly Cell[] Kind;
        public readonly int[] NetA, MaskA, NetB, MaskB;

        public RouteGrid(int w, int h)
        {
            W = w; H = h;
            Kind = new Cell[w * h];
            NetA = Enumerable.Repeat(-1, w * h).ToArray();
            NetB = Enumerable.Repeat(-1, w * h).ToArray();
            MaskA = new int[w * h];
            MaskB = new int[w * h];
        }

        private RouteGrid(RouteGrid o)
        {
            W = o.W; H = o.H;
            Kind = o.Kind;   // never written after layout, so shared
            NetA = (int[])o.NetA.Clone(); MaskA = (int[])o.MaskA.Clone();
            NetB = (int[])o.NetB.Clone(); MaskB = (int[])o.MaskB.Clone();
        }

        public RouteGrid Clone() => new(this);

        public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < W && y < H;

        /// <summary>Adds sides to a net's mask in a cell. Returns true when the cell had no line before.</summary>
        public bool Add(int c, int net, int bits)
        {
            if (NetA[c] == -1)   { NetA[c] = net; MaskA[c] = bits; return true; }
            if (NetA[c] == net)  { MaskA[c] |= bits; return false; }
            if (NetB[c] == -1)   { NetB[c] = net; MaskB[c] = bits; return false; }
            if (NetB[c] == net)  { MaskB[c] |= bits; return false; }
            MaskA[c] |= bits;    // a relaxed route forced through a full cell; rare
            return false;
        }
    }

    // The layout of the scene last shown, rebuilt when the scene changes.
    private Scene.Scene? _laidOut;
    private readonly Dictionary<Area, (int X, int Y)> _boxAt = new();
    private readonly List<(Section Section, int X, int Y, int W, int H, string Title)> _sectionBoxes = new();
    private readonly List<Link> _links = new();          // solid and dashed, routed once per scene
    private readonly List<Link> _viewLinks = new();      // landscapes, routed per area stood in
    private readonly List<bool> _netDashed = new();      // net id → drawn dashed
    private readonly List<bool> _netView = new();        // net id → a landscape net
    private int _layoutNets;                             // nets the layout made; views' come after
    private RouteGrid _grid = new(1, 1);
    private int _canvasW, _canvasH;

    // Landscapes from the area stood in, laid over a copy of the grid.
    private Area? _overlayFor;
    private RouteGrid? _overlay;
    private readonly List<Link> _overlayLinks = new();

    // Search scratch, reused between routes.
    private float[] _g = Array.Empty<float>();
    private int[] _parent = Array.Empty<int>();
    private int[] _stamp = Array.Empty<int>();
    private int _stampNow;

    // View: the canvas cell at the viewport's top-left.
    private int _viewX, _viewY;
    private bool _recentre = true;

    // The pad, as drawn last frame, for hit-testing.
    private readonly List<(int X, int Y, PadArrow Arrow)> _padCells = new();
    private PadArrow _hovered = PadArrow.None;

    /// <summary>Centres the view on the next render's <c>focus</c> (or <c>here</c>), as the pad's centre does.</summary>
    public void Recentre() => _recentre = true;

    /// <summary>
    /// The view does not move: every render puts the middle of <c>here</c>'s card — where the
    /// member's avatar stands — on the middle cell of the whole terminal, whatever the canvas's
    /// edges, and the pad is neither drawn nor answered (the arrow keys pan nothing). The childhood
    /// is played on one card, and its tree grows round a figure that stays where the eye left it.
    /// </summary>
    public bool Pinned { get; set; }

    /// <summary>
    /// Records the cursor. Returns true when the pad arm under it changed, the caller's cue to tick.
    /// </summary>
    public bool SetHover(int cellX, int cellY)
    {
        var arrow = ArrowAt(cellX, cellY);
        if (arrow == _hovered) return false;
        _hovered = arrow;
        return arrow != PadArrow.None;
    }

    /// <summary>Whether the cursor is on an arm of the pad, as last recorded by <see cref="SetHover"/>.</summary>
    public bool PadArrowHovered => _hovered != PadArrow.None;

    /// <summary>
    /// Which arm of the pad the cursor is on, as a hover key ("pad:Up"…), or null. Each arm is its own
    /// button: one key for the whole pad meant sliding from one arm to the next made no tick.
    /// </summary>
    public string? PadArrowHoverKey => _hovered == PadArrow.None ? null : $"pad:{_hovered}";

    // A press kept on an arm goes on panning: the click made the first step, and after a moment
    // every tick makes a smaller one.
    private const int HoldDelayMs = 350;
    private long _heldSince;

    /// <summary>
    /// Called every tick with whether the button is down: a press kept on an arm of the pad keeps
    /// the map moving, by an arrow key's step a tick, once it has been held a moment. True when the
    /// view moved, for a caller that draws on events to draw again.
    /// </summary>
    public bool Hold(bool buttonDown)
    {
        if (!buttonDown || _hovered is PadArrow.None or PadArrow.Centre) { _heldSince = 0; return false; }
        long now = Environment.TickCount64;
        if (_heldSince == 0) { _heldSince = now; return false; }
        if (now - _heldSince < HoldDelayMs) return false;
        switch (_hovered)
        {
            case PadArrow.Up:    Pan(0, -KeyStepY); break;
            case PadArrow.Down:  Pan(0,  KeyStepY); break;
            case PadArrow.Left:  Pan(-KeyStepX, 0); break;
            case PadArrow.Right: Pan( KeyStepX, 0); break;
        }
        return true;
    }

    /// <summary>
    /// A click on the pad. Returns true when it landed on an arm and was consumed, so the narration
    /// does not also act on it.
    /// </summary>
    public bool HandleClick(int cellX, int cellY)
    {
        switch (ArrowAt(cellX, cellY))
        {
            case PadArrow.Up:     Pan(0, -PanStepY); break;
            case PadArrow.Down:   Pan(0,  PanStepY); break;
            case PadArrow.Left:   Pan(-PanStepX, 0); break;
            case PadArrow.Right:  Pan( PanStepX, 0); break;
            case PadArrow.Centre: _recentre = true;  break;
            default: return false;
        }
        return true;
    }

    /// <summary>
    /// An arrow key: a smaller step than the pad's, since a held key repeats. Returns false for any
    /// other key, so the key is not swallowed.
    /// </summary>
    public bool HandleKey(OpenTK.Windowing.GraphicsLibraryFramework.Keys key)
    {
        if (Pinned) return false;
        switch (key)
        {
            case OpenTK.Windowing.GraphicsLibraryFramework.Keys.Up:    Pan(0, -KeyStepY); return true;
            case OpenTK.Windowing.GraphicsLibraryFramework.Keys.Down:  Pan(0,  KeyStepY); return true;
            case OpenTK.Windowing.GraphicsLibraryFramework.Keys.Left:  Pan(-KeyStepX, 0); return true;
            case OpenTK.Windowing.GraphicsLibraryFramework.Keys.Right: Pan( KeyStepX, 0); return true;
            default: return false;
        }
    }

    /// <summary>Moves the view; the next render clamps it to the canvas.</summary>
    private void Pan(int dx, int dy)
    {
        _viewX += dx;
        _viewY += dy;
    }

    private PadArrow ArrowAt(int x, int y)
    {
        foreach (var c in _padCells)
            if (c.X == x && c.Y == y) return c.Arrow;
        return PadArrow.None;
    }

    // ── Rendering ────────────────────────────────────────────────────────────

    /// <summary>
    /// Draws the map into the rectangle [<paramref name="left"/>, <paramref name="left"/> +
    /// <paramref name="width"/>) × [<paramref name="top"/>, <paramref name="top"/> +
    /// <paramref name="height"/>), which the caller has already cleared.
    /// </summary>
    /// <para>A menu passes <paramref name="icons"/> (its routines), the one under the cursor and the
    /// one selected, and <paramref name="focus"/> to centre on where nobody stands. The selected icon
    /// blinks when the caller alternates <paramref name="selectedLit"/>: off, it is drawn inverted.</para>
    /// <para>With <paramref name="party"/>, a walk is being shown: the party's glyph is drawn on that
    /// canvas cell, and the view follows it while <paramref name="follow"/> (once the walk has ended
    /// it is left where it is, for the pad and the arrows). What the walk has yet to reach is drawn as
    /// it was before the move: <paramref name="withheld"/> are the visit keys it recorded and has not
    /// come to yet.</para>
    /// <para>The narration passes <paramref name="overlay"/>, which draws over the finished map and
    /// names what it drew for <see cref="IconAt"/>.</para>
    public void Render(TerminalHUD terminal, Scene.Scene? scene, Area? here, TimePeriod period,
                       int left, int top, int width, int height, (int X, int Y)? party = null,
                       bool follow = true, IReadOnlySet<string>? withheld = null,
                       IReadOnlyList<MapIcon>? icons = null, object? hoveredIcon = null,
                       object? selectedIcon = null, Area? focus = null,
                       int footRows = 0, bool selectedLit = true, IMapOverlay? overlay = null)
    {
        _padCells.Clear();
        if (scene == null || scene.Sections.Count == 0)
        {
            terminal.Text(left + 2, top + 1, "(no scene to map)", Config.Colors.MediumGray50, Canvas);
            return;
        }

        EnsureLayout(scene);
        if (_overlay == null || !ReferenceEquals(_overlayFor, here))
            RouteViewsFrom(here);

        // The pad floats over the map's top-right corner. A caller that draws a button over the
        // panel's last rows stops the map short of them (footRows).
        int mapTop = top;
        int mapH = height - footRows;

        if (party is { } p)
        {
            if (follow)
            {
                _viewX = ClampView(p.X - width / 2, _canvasW, width);
                _viewY = ClampView(p.Y - mapH / 2, _canvasH, mapH);
            }
            _recentre = true;   // the map opened after a walk is centred on where it ended
        }
        else if (_recentre && (here ?? focus) is { } anchor && _boxAt.TryGetValue(anchor, out var hp))
        {
            _viewX = ClampView(hp.X + BoxW / 2 - width / 2, _canvasW, width);
            _viewY = ClampView(hp.Y + BoxH / 2 - mapH / 2, _canvasH, mapH);
            _recentre = false;
        }
        else if (_recentre)
        {
            // Nothing to centre on: the canvas as it always stood, centred where it is narrower.
            _viewX = ClampView(_viewX, _canvasW, width);
            _viewY = ClampView(_viewY, _canvasH, mapH);
        }
        // Panned by hand, the view may go past the canvas's edges by half the view: a card at an
        // edge can be brought out from under the legend or the pad. Centring and a walk keep to the canvas.
        _viewX = ClampView(_viewX, _canvasW, width, width / 2);
        _viewY = ClampView(_viewY, _canvasH, mapH, mapH / 2);
        if (Pinned && here != null && _boxAt.ContainsKey(here))
        {
            var (mx, my) = Middle(here);
            _viewX = mx - (terminal.Width / 2 - left);
            _viewY = my - (terminal.Height / 2 - mapTop);
        }

        var (glyphs, fgs, bgs) = Paint(scene, here, period, withheld, icons, hoveredIcon, selectedIcon, selectedLit, overlay);
        _shownAt = (left, mapTop, width, mapH);

        for (int y = 0; y < mapH; y++)
        {
            int cy = _viewY + y;
            if (cy < 0 || cy >= _canvasH) continue;
            for (int x = 0; x < width; x++)
            {
                int cx = _viewX + x;
                if (cx < 0 || cx >= _canvasW) continue;
                int c = cy * _canvasW + cx;
                if (!_fineOn[c])
                {
                    terminal.SetCell(left + x, mapTop + y, glyphs[c], fgs[c], bgs[c]);
                    continue;
                }
                // A cell drawn in half cells keeps a glyph of its own for `dump` (the first of its
                // halves that is not blank), inked invisibly: the map's ground is see-through, so
                // the halves stand on the cell's own ground and not on a second veil of their own.
                char shown = ' ';
                for (int q = 0; q < 4 && shown == ' '; q++) shown = _fineG[c * 4 + q];
                terminal.SetCell(left + x, mapTop + y, shown, NoGround, bgs[c]);
                for (int q = 0; q < 4; q++)
                    terminal.Fine.SetCell((left + x) * 2 + q % 2, (mapTop + y) * 2 + q / 2,
                                          _fineG[c * 4 + q], _fineFg[c * 4 + q], _fineBg[c * 4 + q]);
                terminal.MarkFine(left + x, mapTop + y);
            }
        }

        if (party is { } at)
        {
            int px = at.X - _viewX, py = at.Y - _viewY;
            if (px >= 0 && px < width && py >= 0 && py < mapH)
                terminal.SetCell(left + px, mapTop + py, Config.GlyphSphere.ProtagonistChar, PartyInk,
                                 bgs[at.Y * _canvasW + at.X]);
        }

        if (!Pinned) RenderPad(terminal, left + width - 6, top);
    }

    /// <summary>
    /// Keeps the canvas on screen: a canvas narrower than the view is centred in it, a wider one may
    /// be panned until its edge meets the view's and no further — or, with <paramref name="margin"/>,
    /// that many cells further, the canvas narrower than the view moving that far off its middle.
    /// </summary>
    private static int ClampView(int view, int canvas, int viewport, int margin = 0)
        => canvas <= viewport
            ? Math.Clamp(view, (canvas - viewport) / 2 - margin, (canvas - viewport) / 2 + margin)
            : Math.Clamp(view, -margin, canvas - viewport + margin);

    private (char[], Vector4[], Vector4[]) Paint(Scene.Scene scene, Area? here, TimePeriod period,
                                                 IReadOnlySet<string>? withheld,
                                                 IReadOnlyList<MapIcon>? icons, object? hoveredIcon,
                                                 object? selectedIcon, bool selectedLit, IMapOverlay? overlay)
    {
        _iconCells.Clear();
        _paintedHere = here;
        var iconsOf = (icons ?? Array.Empty<MapIcon>()).GroupBy(i => i.Area)
                                                        .ToDictionary(g => g.Key, g => g.ToList());
        var grid = _overlay ?? _grid;
        int w = _canvasW, h = _canvasH;
        if (_paintGlyphs.Length != w * h)
        {
            _paintGlyphs = new char[w * h];
            _paintFgs = new Vector4[w * h];
            _paintBgs = new Vector4[w * h];
            _paintKnown = new Known[w * h];
        }
        var glyphs = _paintGlyphs;
        var fgs = _paintFgs;
        var bgs = _paintBgs;
        Array.Fill(glyphs, ' ');
        Array.Clear(fgs);
        Array.Fill(bgs, Canvas);
        if (_fineOn.Length != w * h)
        {
            _fineOn = new bool[w * h];
            _fineG = new char[w * h * 4];
            _fineFg = new Vector4[w * h * 4];
            _fineBg = new Vector4[w * h * 4];
        }
        else Array.Clear(_fineOn);
        if (_groundOn.Length != w * h) _groundOn = new bool[w * h];
        else Array.Clear(_groundOn);

        void Put(int x, int y, char ch, Vector4 fg, Vector4? bg = null)
        {
            if (x < 0 || y < 0 || x >= w || y >= h) return;
            int c = y * w + x;
            glyphs[c] = ch; fgs[c] = fg;
            _fineOn[c] = false;
            _groundOn[c] = false;
            if (bg is { } b) bgs[c] = b;
        }

        // What the party knows (AreaVisits): a way gone by, else taken in by an observation; an
        // area stood in, else nothing — an area is visited or unknown. A walk being shown holds back
        // what it has not reached yet.
        bool Held(string key) => withheld != null && withheld.Contains(key);
        var visited = new HashSet<Area>(_boxAt.Keys.Where(a => scene.VisitedAreas.Contains(a.StableKey) && !Held(a.StableKey)));
        if (here != null) visited.Add(here);
        Known LinkKnown(Link l) => scene.TakenLinks.Contains(l.Key) && !Held(l.Key) ? Known.Visited
                                 : scene.SeenLinks.Contains(l.Key) ? Known.Seen
                                 : Known.Unknown;
        Known AreaKnown(Area a) => visited.Contains(a) ? Known.Visited : Known.Unknown;

        // A cell is as known as the best-known line through it: a trunk the party walked stays lit
        // where an unknown branch leaves it.
        var cellKnown = _paintKnown;
        Array.Clear(cellKnown);
        if (_lineAt.Length != w * h) _lineAt = new Link?[w * h];
        else Array.Clear(_lineAt);
        _paintedLinkKnown.Clear();
        foreach (var link in _links.Concat(_overlayLinks))
        {
            var k = LinkKnown(link);
            _paintedLinkKnown[link] = k;
            foreach (int c in link.Path.Count > 0 ? link.Path : link.Cells)
                if (_lineAt[c] == null || k > cellKnown[c])
                {
                    cellKnown[c] = k;
                    _lineAt[c] = link;
                }
        }
        _paintedKnown.Clear();
        foreach (var a in _boxAt.Keys) _paintedKnown[a] = AreaKnown(a);

        // Sections: a tinted panel inside a one-cell frame of a deeper tint, the name on a tab.
        foreach (var (section, sx, sy, sw, sh, title) in PictureOnly ? new() : _sectionBoxes)
        {
            var fill  = section.IsInterior ? InteriorFill  : OutdoorFill;
            var frame = section.IsInterior ? InteriorFrame : OutdoorFrame;
            var tab   = section.IsInterior ? InteriorTab   : OutdoorTab;
            var ink   = section.IsInterior ? InteriorTitle : OutdoorTitle;
            // As known as its best-known area: one nothing is known of is barely lifted off the canvas.
            var sectionKnown = section.Areas.Where(a => _boxAt.ContainsKey(a))
                .Select(AreaKnown).DefaultIfEmpty(Known.Unknown).Max();
            float k = KnownShade(sectionKnown);
            fill = Shade(fill, k); frame = Shade(frame, k); tab = Shade(tab, k); ink = Shade(ink, k);
            bool named = sectionKnown != Known.Unknown;
            if (Narration)
            {
                // The narration's map is an old map: a thin rule round each panel, rounded at the
                // corners, and the name in a cartouche on the top rule.
                var rule = Shade(section.IsInterior ? InteriorRule : OutdoorRule, k);
                for (int y = sy; y < sy + sh; y++)
                    for (int x = sx; x < sx + sw; x++)
                    {
                        bool top = y == sy, bottom = y == sy + sh - 1, left = x == sx, right = x == sx + sw - 1;
                        char g = top && left ? '╭' : top && right ? '╮' : bottom && left ? '╰' : bottom && right ? '╯'
                               : top || bottom ? '─' : left || right ? '│' : ' ';
                        Put(x, y, g, rule, fill);
                    }
                string cartouche = "┤ " + (named ? title.Trim() : "???") + " ├";
                for (int i = 0; i < cartouche.Length && sx + 3 + i < sx + sw - 2; i++)
                {
                    bool word = i > 1 && i < cartouche.Length - 2;
                    Put(sx + 3 + i, sy, cartouche[i], word ? (named ? ink : UnknownInk) : rule, fill);
                }
                continue;
            }
            for (int y = sy; y < sy + sh; y++)
                for (int x = sx; x < sx + sw; x++)
                {
                    bool edge = y == sy || y == sy + sh - 1 || x == sx || x == sx + sw - 1;
                    Put(x, y, ' ', fill, edge ? frame : fill);
                }
            // A building nobody has seen into or up to keeps its name.
            string shown = named ? title : " ??? ".PadRight(title.Length);
            for (int i = 0; i < shown.Length; i++)
                Put(sx + 2 + i, sy, shown[i], named ? ink : UnknownInk, tab);
        }

        if (Narration) PaintGround(new MapCanvas(this, glyphs, fgs, bgs), visited);

        // The narration's cards stand in a thin frame, rounded at the corners, which a line
        // reaching the card crosses.
        _hoverCells.Clear();
        if (Narration)
            foreach (var (area, (bx, by)) in _boxAt)
            {
                var known = AreaKnown(area);
                bool isHere = here != null && area.Id == here.Id;
                bool hovered = HoverCard == area.Id && !isHere;
                var rule = hovered ? HoverRule : isHere ? HereRule : known == Known.Visited ? CardRule : Shade(CardRule, 0.4f);
                int x0 = bx - 1, x1 = bx + BoxW, y0 = by - 1, y1 = by + BoxH;
                for (int x = x0 + 1; x < x1; x++) { Put(x, y0, '─', rule); Put(x, y1, '─', rule); }
                for (int y = y0 + 1; y < y1; y++) { Put(x0, y, '│', rule); Put(x1, y, '│', rule); }
                Put(x0, y0, '╭', rule); Put(x1, y0, '╮', rule); Put(x0, y1, '╰', rule); Put(x1, y1, '╯', rule);
                if (hovered)
                {
                    for (int x = x0; x <= x1; x++) { HoverCell(x, y0); HoverCell(x, y1); }
                    for (int y = y0; y <= y1; y++) { HoverCell(x0, y); HoverCell(x1, y); }
                }
            }

        void HoverCell(int x, int y)
        {
            if (x >= 0 && y >= 0 && x < w && y < h) _hoverCells.Add(y * w + x);
        }

        // Lines, from what each cell's sides are.
        for (int c = 0; c < w * h; c++)
        {
            if (grid.NetA[c] == -1) continue;
            int x = c % w, y = c / w;
            var kind = grid.Kind[c];
            var known = cellKnown[c];
            if (grid.NetB[c] != -1)
            {
                // Two nets crossing: the horizontal one runs heavy over a light vertical.
                int horizontalNet = (grid.MaskA[c] & Horizontal) != 0 ? grid.NetA[c] : grid.NetB[c];
                Put(x, y, Narration ? '┼' : '┿', LineColor(horizontalNet, known));
            }
            else if (Narration)
                // The old map's roads: thin, rounded, a door's or a stair's dashed, and a way
                // nobody knows only dotted in.
                Put(x, y, RoadGlyph(grid.MaskA[c], known == Known.Unknown ? 2 : _netDashed[grid.NetA[c]] ? 1 : 0),
                    LineColor(grid.NetA[c], known));
            else
                // An unknown way is drawn plain whatever it is: its kind is not known either.
                Put(x, y, LineGlyph(grid.MaskA[c], _netDashed[grid.NetA[c]] && known != Known.Unknown),
                    LineColor(grid.NetA[c], known));
        }

        // The way pointed at, lit from card to card over whatever trunk it shares.
        _litCells.Clear();
        if (LitWay is { } lit && _links.Concat(_overlayLinks).FirstOrDefault(l => l.Key == lit) is { } litLink)
            foreach (int c in litLink.Path.Count > 0 ? litLink.Path : litLink.Cells)
                if (grid.NetA[c] != -1) { fgs[c] = LitLine; _litCells.Add(c); }

        PaintExit(Put);

        // Areas over everything: a card, the name on a coloured band, the detail under it.
        foreach (var (area, (bx, by)) in _boxAt)
        {
            bool isHere = here != null && area.Id == here.Id;
            var known = AreaKnown(area);
            var band = isHere ? HereBand : area.IsPrivate ? PrivateBand : area.IsProtected ? ProtectedBand : BoxBand;
            var fill = isHere ? HereFill : area.IsPrivate ? PrivateFill : area.IsProtected ? ProtectedFill : BoxFill;
            var ink  = isHere ? HereName : area.IsPrivate ? PrivateName : area.IsProtected ? ProtectedName : BoxName;
            bool hoveredCard = Narration && HoverCard == area.Id && !isHere;
            if (hoveredCard) { band = HoverBand; ink = HoverName; }
            else if (known == Known.Unknown)
            {
                // Not even whose ground it is: an unknown private room looks like any other.
                band = UnknownBand; fill = UnknownFill; ink = UnknownInk;
            }
            int nameRow = by + StripRows;
            for (int y = by; y < by + BoxH; y++)
                for (int x = bx; x < bx + BoxW; x++)
                {
                    Put(x, y, ' ', DarkText, y < nameRow ? UnknownFill : y < nameRow + 2 ? band : fill);
                    if (hoveredCard && y >= nameRow && y < nameRow + 2) HoverCell(x, y);
                }
            if (StripRows > 0)
            {
                // A menu's map draws each place as it was last seen; the narration's, as it is now.
                var seenAt = !Narration && scene.SeenPeriods.TryGetValue(area.StableKey, out var last) ? last : period;
                PaintStrip(new MapCanvas(this, glyphs, fgs, bgs), area, bx, by, isHere || !Narration, known, seenAt, scene);
            }

            // The overlay's tokens stand at the right of the name's first row, and what it puts
            // before the name (the scene's eye) at its left.
            int tokenRoom = overlay?.BandRoom(area) ?? 0;
            int lead = known == Known.Unknown ? 0 : overlay?.BandLead(area) ?? 0;
            var name = known == Known.Unknown ? new List<string> { "???" }
                     : WrapName(area.DisplayName, BoxW - 2 - lead - (tokenRoom > 0 ? tokenRoom + 1 : 0), BoxW - 2);
            for (int line = 0; line < (PictureOnly ? 0 : name.Count); line++)
                for (int i = 0; i < name[line].Length; i++)
                    Put(bx + 1 + (line == 0 ? lead : 0) + i, nameRow + line, name[line][i], ink);

            // The narration's third row is the overlay's: what stands in the area.
            if (Narration) continue;

            // Who is about is only known where you stand: a count anywhere else would be a sighting
            // nobody made.
            string tenure = TenureLabel(scene, area);
            string detail = isHere ? $"you · {scene.GetNpcsAt(area, period).Count} npc"
                          : known == Known.Visited ? tenure + RememberedMark(scene, area)
                          : "";
            // The routines learned here take the right of the detail row; the detail keeps what is left.
            var mine = iconsOf.TryGetValue(area, out var list) ? list : null;
            int iconRoom = mine == null ? 0 : Math.Min(mine.Count, BoxW - 2);
            int detailRoom = BoxW - 2 - (iconRoom > 0 ? iconRoom + 1 : 0);
            if (detail.Length > detailRoom) detail = detail[..Math.Max(0, detailRoom)];
            for (int i = 0; i < detail.Length; i++)
                Put(bx + 1 + i, nameRow + 2, detail[i], isHere ? Config.Colors.DarkYellowGrey : Config.Colors.MediumGray50);

            for (int i = 0; i < iconRoom; i++)
            {
                var icon = mine![i];
                int ix = bx + BoxW - 1 - iconRoom + i, iy = nameRow + 2;
                bool more = i == iconRoom - 1 && mine.Count > iconRoom;
                bool hot = Equals(icon.Tag, hoveredIcon), picked = Equals(icon.Tag, selectedIcon);
                // Neighbours alternate two yellows, so a row of icons reads as so many and not as a word.
                var back = !icon.Enabled ? IconOff
                         : hot ? Config.Colors.White
                         : picked ? Config.Colors.BrightYellow
                         : i % 2 == 0 ? IconOn : IconOnAlt;
                if (picked && !hot && !more && !selectedLit)
                    Put(ix, iy, icon.Glyph, icon.Enabled ? Config.Colors.BrightYellow : IconOff, DarkText);
                else
                    Put(ix, iy, more ? '+' : icon.Glyph, DarkText, back);
                if (!more) _iconCells.Add((ix, iy, icon.Tag));
            }
        }

        // A connector's letter, as a badge on a straight stretch only it uses. The narration's map
        // stands the way's symbol there instead (the overlay draws it, as the letter once known),
        // and keeps the badge for a view, which has no symbol on its line.
        foreach (var link in _links.Concat(_overlayLinks))
        {
            if (!link.Dashed || link.Letter < 0) continue;
            var known = LinkKnown(link);
            var badge = link.View ? ViewLine : DashedLine;
            int at = link.Letter;
            if (known == Known.Unknown)
            {
                // The symbol on the line already says a way nobody knows.
                if (!Narration || link.Spots.Count == 0) Put(at % w, at / w, '?', UnknownInk, UnknownBand);
            }
            else
                Put(at % w, at / w, link.Kind, DarkText, known == Known.Seen ? Shade(badge, 0.5f) : badge);
        }

        overlay?.Paint(new MapCanvas(this, glyphs, fgs, bgs));

        return (glyphs, fgs, bgs);
    }

    private Vector4 NetColor(int net) => Narration
        ? (_netView[net] ? OldViewRoad : _netDashed[net] ? OldDoorRoad : OldRoad)
        : _netView[net] ? ViewLine : _netDashed[net] ? DashedLine : SolidLine;

    private Vector4 LineColor(int net, Known known) => known switch
    {
        Known.Visited => NetColor(net),
        Known.Seen    => Shade(NetColor(net), Narration ? 0.6f : 0.45f),
        _             => Narration ? OldUnknownRoad : UnknownLine,
    };

    /// <summary>
    /// The thin glyph of a road on the narration's old map: <paramref name="style"/> 0 a road, 1 a
    /// door's or a stair's dashes, 2 the dots of a way nobody knows. Corners are rounded.
    /// </summary>
    private static char RoadGlyph(int mask, int style)
    {
        const int n = 1 << N, e = 1 << E, s = 1 << S, wv = 1 << W;
        return mask switch
        {
            n or s or (n | s)       => style switch { 0 => '│', 1 => '┆', _ => '┊' },
            e or wv or (e | wv)     => style switch { 0 => '─', 1 => '┄', _ => '┈' },
            n | e                   => '╰',
            e | s                   => '╭',
            s | wv                  => '╮',
            wv | n                  => '╯',
            n | e | s               => '├',
            e | s | wv              => '┬',
            s | wv | n              => '┤',
            wv | n | e              => '┴',
            _                       => '┼',
        };
    }

    /// <summary>
    /// The picture on a card of the narration's map, above its name: the scene box's picture
    /// brought down to the card in braille dots (<see cref="Cathedral.Game.AreaArt.AreaPictures.Strip"/>),
    /// once that picture has been shown whole there (<see cref="StripShown"/>). Where the party
    /// stands it keeps its colours, a little darkened; anywhere else it is greyed and dark, as on an
    /// old map written over — never pulled toward a hue it did not have. A card nobody has stood in,
    /// or whose picture was not shown yet, has none: three dots where it would be.
    /// </summary>
    private void PaintStrip(MapCanvas canvas, Area area, int bx, int by, bool isHere, Known known, TimePeriod period,
        Scene.Scene scene)
    {
        var art = known == Known.Visited && (StripShown?.Invoke(area) ?? true)
            ? Cathedral.Game.AreaArt.AreaPictures.Strip(area, LocationId, period, 2 * BoxW, 2 * StripRows, scene)
            : null;
        if (art == null)
        {
            var dots = Shade(UnknownInk, 0.5f);
            int mid = by + StripRows / 2;
            canvas.Put(bx + BoxW / 2 - 2, mid, '·', dots);
            canvas.Put(bx + BoxW / 2, mid, '·', dots);
            canvas.Put(bx + BoxW / 2 + 2, mid, '·', dots);
            return;
        }
        for (int j = 0; j < art.H; j++)
            for (int i = 0; i < art.W; i++)
            {
                int k = j * art.W + i;
                var fg = Faded(Cathedral.Game.AreaArt.AreaPictures.ToColor(art.Fg[k]), isHere);
                var bg = Faded(Cathedral.Game.AreaArt.AreaPictures.ToColor(art.Bg[k]), isHere);
                canvas.PutHalf(2 * bx + i, 2 * by + j, art.G[k], fg, bg);
            }

        // Darker, and greyer away from where the party stands: never a hue the picture had not.
        static Vector4 Faded(Vector4 c, bool here)
        {
            float grey = here ? 0.15f : 0.65f, light = here ? StripHereLight : StripAwayLight;
            float l = 0.299f * c.X + 0.587f * c.Y + 0.114f * c.Z;
            return new Vector4((c.X + (l - c.X) * grey) * light, (c.Y + (l - c.Y) * grey) * light, (c.Z + (l - c.Z) * grey) * light, 1f);
        }
    }

    /// <summary>How much light a card's picture keeps where the party stands, and anywhere else.</summary>
    private const float StripHereLight = 0.85f, StripAwayLight = 0.55f;

    /// <summary>
    /// Whether <paramref name="area"/>'s picture may be drawn on its card: the narration answers
    /// once the scene box has shown it whole. Unset, every visited card has its picture.
    /// </summary>
    public Func<Area, bool>? StripShown { get; set; }

    /// <summary>Whether the cell is in a card's picture, which the overlay leaves in its own colours.</summary>
    private bool InStrip(int x, int y)
    {
        if (StripRows == 0) return false;
        foreach (var (bx, by) in _boxAt.Values)
            if (x >= bx && x < bx + BoxW && y >= by && y < by + StripRows) return true;
        return false;
    }

    /// <summary>
    /// The old map's ground: round every card the party has stood in, a sparse texture of the kind
    /// of place it is (<see cref="MapGround"/>), thickest beside the card and gone within a few
    /// cells, inside the card's own panel. Nowhere nobody has been. Lines, cards and the trees drawn
    /// later take their cells back.
    /// </summary>
    private void PaintGround(MapCanvas canvas, HashSet<Area> visited)
    {
        if (PictureOnly) return;   // a memory's card stands in the dark, on no ground
        var grid = _overlay ?? _grid;
        foreach (var area in visited)
        {
            if (!_boxAt.TryGetValue(area, out var at)) continue;
            var panel = _sectionBoxes.FirstOrDefault(b => at.X >= b.X && at.X < b.X + b.W && at.Y >= b.Y && at.Y < b.Y + b.H);
            if (panel.Section == null) continue;
            var tex = MapGround.For(area, panel.Section.IsInterior);
            int salt = area.StableKey.Aggregate(17, (h, ch) => unchecked(h * 31 + ch));
            float cx = at.X + BoxW / 2f, cy = at.Y + BoxH / 2f;
            const int ReachX = 14, ReachY = 7;
            int x0 = Math.Max(panel.X + 1, at.X - ReachX), x1 = Math.Min(panel.X + panel.W - 2, at.X + BoxW + ReachX);
            int y0 = Math.Max(panel.Y + 1, at.Y - ReachY), y1 = Math.Min(panel.Y + panel.H - 2, at.Y + BoxH + ReachY);
            bool Ground(int x, int y)
            {
                if (x < x0 || x > x1 || y < y0 || y > y1) return false;
                int c = y * canvas.Width + x;
                return grid.Kind[c] is not (Cell.Box or Cell.BesideBox or Cell.HBorder or Cell.VBorder or Cell.Hard)
                    && grid.NetA[c] == -1 && grid.NetB[c] == -1;
            }
            // Motifs on a loose lattice, each jittered and each one of the kind's few, set more
            // thickly beside the card and thinning out away from it.
            const int StepX = 6, StepY = 3;
            for (int ly = y0; ly <= y1; ly += StepY)
                for (int lx = x0 + (ly / StepY % 2) * StepX / 2; lx <= x1; lx += StepX)
                {
                    int mx0 = lx + (int)(MapGround.Hash(lx, ly, salt + 3) * 3) - 1;
                    int my0 = ly + (int)(MapGround.Hash(lx, ly, salt + 4) * 2);
                    float dx = Math.Max(0f, Math.Abs(mx0 + 1 - cx) - BoxW / 2f) / 1.8f;
                    float dy = Math.Max(0f, Math.Abs(my0 + 0.5f - cy) - BoxH / 2f);
                    float near = 1f - MathF.Sqrt(dx * dx + dy * dy) / 8f;
                    if (near <= 0f) continue;
                    if (MapGround.Hash(lx, ly, salt) >= tex.Density * MathF.Pow(near, 0.7f)) continue;
                    var motif = tex.Motifs[(int)(MapGround.Hash(lx, ly, salt + 1) * tex.Motifs.Length)];
                    var ink = MapGround.Ink(tex.Hue, near);
                    for (int r = 0; r < motif.Length; r++)
                        for (int i = 0; i < motif[r].Length; i++)
                        {
                            char mark = motif[r][i];
                            if (mark == ' ') continue;
                            int mx = mx0 + i, my = my0 + r;
                            // A mark or two missing: a hand drew it, not a stamp.
                            if (MapGround.Hash(mx, my, salt + 2) < 0.12f) continue;
                            if (!Ground(mx, my) || canvas.GlyphAt(mx, my) != ' ') continue;
                            canvas.PutGround(mx, my, mark, ink);
                        }
                }
        }
    }

    /// <summary>How much of its colour a thing keeps at each degree of knowledge.</summary>
    private static float KnownShade(Known known) => known switch
    {
        Known.Visited => 1f,
        Known.Seen    => SeenShade,
        _             => UnknownShade,
    };

    private static Vector4 Shade(Vector4 c, float k) => new(c.X * k, c.Y * k, c.Z * k, 1f);

    /// <summary>The heavy box-drawing glyph for the sides a line uses; dashed on straight runs.</summary>
    private static char LineGlyph(int mask, bool dashed)
    {
        const int n = 1 << N, e = 1 << E, s = 1 << S, wv = 1 << W;
        return mask switch
        {
            n or s or (n | s)       => dashed ? '┇' : '┃',
            e or wv or (e | wv)     => dashed ? '┅' : '━',
            n | e                   => '┗',
            e | s                   => '┏',
            s | wv                  => '┓',
            wv | n                  => '┛',
            n | e | s               => '┣',
            e | s | wv              => '┳',
            s | wv | n              => '┫',
            wv | n | e              => '┻',
            _                       => '╋',
        };
    }

    /// <summary>A card's name on its two rows, the first of them only <paramref name="firstWidth"/> wide.</summary>
    private static List<string> WrapName(string text, int firstWidth, int width)
    {
        var lines = new List<string>();
        string line = "";
        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            int limit = Math.Max(1, lines.Count == 0 ? firstWidth : width);
            string w = word.Length > limit ? word[..limit] : word;
            if (line.Length == 0) line = w;
            else if (line.Length + 1 + w.Length <= limit) line += " " + w;
            else { lines.Add(line); line = word.Length > width ? word[..width] : word; }
        }
        if (line.Length > 0) lines.Add(line);
        if (lines.Count > 2)
        {
            lines = lines.Take(2).ToList();
            string last = lines[^1];
            lines[^1] = (last.Length >= width ? last[..(width - 1)] : last) + "…";
        }
        return lines;
    }

    private static List<string> Wrap(string text, int width, int maxLines)
    {
        var lines = new List<string>();
        string line = "";
        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            string w = word.Length > width ? word[..width] : word;
            if (line.Length == 0) line = w;
            else if (line.Length + 1 + w.Length <= width) line += " " + w;
            else { lines.Add(line); line = w; }
        }
        if (line.Length > 0) lines.Add(line);
        if (lines.Count > maxLines)
        {
            lines = lines.Take(maxLines).ToList();
            string last = lines[^1];
            lines[^1] = (last.Length >= width ? last[..(width - 1)] : last) + "…";
        }
        return lines;
    }

    /// <summary>
    /// The pan pad, five cells by three:
    /// <code>
    ///   ▲
    /// ◄ ● ►
    ///   ▼
    /// </code>
    /// The centre re-centres on the party.
    /// </summary>
    private void RenderPad(TerminalHUD terminal, int x, int y)
    {
        void Arm(int ax, int ay, char ch, PadArrow arrow)
        {
            var fg = _hovered == arrow ? Config.NarrativeUI.MapArrowHoverColor : Config.NarrativeUI.MapArrowColor;
            var back = _hovered == arrow ? Config.NarrativeUI.MapArrowHoverBackgroundColor : Canvas;
            terminal.SetCell(ax, ay, ch, fg, back);
            _padCells.Add((ax, ay, arrow));
        }
        Arm(x + 2, y,     '▲', PadArrow.Up);
        Arm(x,     y + 1, '◄', PadArrow.Left);
        Arm(x + 2, y + 1, '●', PadArrow.Centre);
        Arm(x + 4, y + 1, '►', PadArrow.Right);
        Arm(x + 2, y + 2, '▼', PadArrow.Down);
    }

    // ── Drawing over the map ─────────────────────────────────────────────────

    /// <summary>
    /// The finished map, handed to an <see cref="IMapOverlay"/> to draw over: cells are the map's own
    /// canvas cells, so what is drawn pans with it. A cell given a <see cref="Hit"/> tag answers
    /// <see cref="IconAt"/> with it, which is how a symbol is found under the pointer.
    /// </summary>
    public sealed class MapCanvas
    {
        private readonly LocationMap _map;
        private readonly char[] _glyphs;
        private readonly Vector4[] _fgs, _bgs;

        internal MapCanvas(LocationMap map, char[] glyphs, Vector4[] fgs, Vector4[] bgs)
        {
            _map = map; _glyphs = glyphs; _fgs = fgs; _bgs = bgs;
        }

        public int Width => _map._canvasW;
        public int Height => _map._canvasH;

        /// <summary>A card's width and height in cells.</summary>
        public int CardWidth => _map.BoxW;
        public int CardHeight => _map.BoxH;

        /// <summary>The row of a card its name starts on, counted from its top: under its picture, if it has one.</summary>
        public int CardNameRow => _map.StripRows;

        /// <summary>Whether one of the map's lines runs through the cell.</summary>
        public bool IsLine(int x, int y) => InBounds(x, y) && (_map._overlay ?? _map._grid).NetA[y * Width + x] != -1;

        /// <summary>
        /// Which sides the map's lines leave the cell by (1 north, 2 east, 4 south, 8 west), 0 where
        /// no line runs: a tree's stroke may cross a line, never run along one.
        /// </summary>
        public int LineSides(int x, int y)
        {
            if (!InBounds(x, y)) return 0;
            var g = _map._overlay ?? _map._grid;
            int c = y * Width + x;
            int m = (g.NetA[c] != -1 ? g.MaskA[c] : 0) | (g.NetB[c] != -1 ? g.MaskB[c] : 0);
            int sides = 0;
            if ((m & (1 << N)) != 0) sides |= 1;
            if ((m & (1 << E)) != 0) sides |= 2;
            if ((m & (1 << S)) != 0) sides |= 4;
            if ((m & (1 << W)) != 0) sides |= 8;
            return sides;
        }

        /// <summary>Whether a section's edge or its title stands on the cell.</summary>
        public bool IsBorder(int x, int y)
            => InBounds(x, y) && _map._grid.Kind[y * Width + x] is Cell.HBorder or Cell.VBorder or Cell.Hard;

        /// <summary>
        /// Which section edge stands on the cell: 0 none, 1 a top or bottom edge (crossed going
        /// down), 2 a side (crossed going across), 3 a corner or a title (never crossed).
        /// </summary>
        public int BorderAxis(int x, int y)
            => !InBounds(x, y) ? 3 : _map._grid.Kind[y * Width + x] switch
            {
                Cell.HBorder => 1,
                Cell.VBorder => 2,
                Cell.Hard    => 3,
                _            => 0,
            };

        /// <summary>Whether the cell is in the ring round a card, where its frame is drawn.</summary>
        public bool BesideCard(int x, int y) => InBounds(x, y) && _map._grid.Kind[y * Width + x] == Cell.BesideBox;

        /// <summary>The rows under a card an overlay may hang its trees on, a blank one left above the next card.</summary>
        public int TreeRows => TreeRoom - 1;

        /// <summary>The top-left cell of <paramref name="area"/>'s card, or null when the map has none.</summary>
        public (int X, int Y)? CardOf(Area area) => _map._boxAt.TryGetValue(area, out var at) ? at : null;

        /// <summary>The cell of the way out's glyph, or null when none was laid.</summary>
        public (int X, int Y)? Exit => _map.ExitCell;

        /// <summary>
        /// Where the symbol of the way recorded as <paramref name="key"/> stands on its line: empty
        /// when the map draws no line for it, one spot on a short line, one near each card on a
        /// long one.
        /// </summary>
        public IReadOnlyList<WaySpot> WaySpots(string key)
            => _map._waySymbols.TryGetValue(key, out var link) ? link.Spots : Array.Empty<WaySpot>();

        /// <summary>The cells of the line the way recorded as <paramref name="key"/> runs on, card to card; empty when it has none.</summary>
        public IReadOnlyList<(int X, int Y)> WayCells(string key)
            => _map._waySymbols.TryGetValue(key, out var link)
               ? (link.Path.Count > 0 ? link.Path : link.Cells).Select(c => (c % Width, c / Width)).ToList()
               : Array.Empty<(int, int)>();

        /// <summary>Whether the cell is on the way lit (<see cref="LitWay"/>).</summary>
        public bool IsLitLine(int x, int y) => InBounds(x, y) && (_map._litCells.Contains(y * Width + x) || _map._hoverCells.Contains(y * Width + x));

        /// <summary>Whether the cell is in the picture of a card, above its name.</summary>
        public bool InStrip(int x, int y) => _map.InStrip(x, y);

        /// <summary>
        /// Marks in <paramref name="mask"/> (a cell to an entry, row by row) every cell
        /// <see cref="InStrip"/> or <see cref="IsLitLine"/> answers yes for: what a tint over the
        /// whole canvas reads once rather than asks of every cell.
        /// </summary>
        public void MarkStripsAndLitLines(bool[] mask)
        {
            int cells = Width * Height;
            if (_map.StripRows > 0)
                foreach (var (bx, by) in _map._boxAt.Values)
                    for (int y = Math.Max(0, by); y < Math.Min(Height, by + _map.StripRows); y++)
                        for (int x = Math.Max(0, bx); x < Math.Min(Width, bx + _map.BoxW); x++)
                            mask[y * Width + x] = true;
            foreach (int c in _map._litCells) if (c >= 0 && c < cells) mask[c] = true;
            foreach (int c in _map._hoverCells) if (c >= 0 && c < cells) mask[c] = true;
        }

        /// <summary>Whether the area's scene has been shown whole, where that is waited for (<see cref="StripShown"/>).</summary>
        public bool PictureShown(Area area) => _map.StripShown?.Invoke(area) ?? true;

        /// <summary>Whether a card stands on the cell: nothing hung from a line is drawn over one.</summary>
        public bool IsCard(int x, int y) => InBounds(x, y) && _map._grid.Kind[y * Width + x] == Cell.Box;

        public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

        /// <summary>
        /// While set, told of every <see cref="Put"/> (half false, the cell) and <see cref="PutHalf"/>
        /// (half true, the half cell) — what an overlay draws, kept so it can be drawn again.
        /// </summary>
        public Action<bool, int, int, char, Vector4, Vector4?>? Recorder { get; set; }

        /// <summary>Draws a glyph; <paramref name="bg"/> null keeps the ground under it.</summary>
        public void Put(int x, int y, char ch, Vector4 fg, Vector4? bg = null)
        {
            if (!InBounds(x, y)) return;
            Recorder?.Invoke(false, x, y, ch, fg, bg);
            int c = y * Width + x;
            _glyphs[c] = ch; _fgs[c] = fg;
            _map._fineOn[c] = false;
            _map._groundOn[c] = false;
            if (bg is { } b) _bgs[c] = b;
        }

        /// <summary>
        /// Draws a glyph in a half cell: (2x, 2y) is the top-left quarter of cell (x, y). The cell's
        /// own glyph gives way to its four halves (the others blank), and stays that way until
        /// something is <see cref="Put"/> on it. The halves stand on the cell's ground.
        /// </summary>
        public void PutHalf(int hx, int hy, char ch, Vector4 fg, Vector4? bg = null)
        {
            if (hx < 0 || hy < 0) return;
            int x = hx / 2, y = hy / 2;
            if (!InBounds(x, y)) return;
            Recorder?.Invoke(true, hx, hy, ch, fg, bg);
            int c = y * Width + x;
            if (!_map._fineOn[c])
            {
                _map._fineOn[c] = true;
                _glyphs[c] = ' ';
                for (int q = 0; q < 4; q++)
                {
                    _map._fineG[c * 4 + q] = ' '; _map._fineFg[c * 4 + q] = fg; _map._fineBg[c * 4 + q] = NoGround;
                }
            }
            int k = c * 4 + (hy % 2) * 2 + hx % 2;
            _map._fineG[k] = ch; _map._fineFg[k] = fg;
            // A half's own ground covers the cell's; with none, the cell's shows through.
            _map._fineBg[k] = bg ?? NoGround;
        }

        /// <summary>Takes a cell's half cells away, leaving it blank on its ground.</summary>
        public void ClearHalves(int x, int y)
        {
            if (!InBounds(x, y) || !_map._fineOn[y * Width + x]) return;
            _map._fineOn[y * Width + x] = false;
            _glyphs[y * Width + x] = ' ';
        }

        /// <summary>Whether the cell is drawn in half cells.</summary>
        public bool IsFine(int x, int y) => InBounds(x, y) && _map._fineOn[y * Width + x];

        /// <summary>The glyph in a half cell: a space where nothing was drawn.</summary>
        public char HalfAt(int hx, int hy)
        {
            int x = hx / 2, y = hy / 2;
            if (hx < 0 || hy < 0 || !InBounds(x, y) || !_map._fineOn[y * Width + x]) return ' ';
            return _map._fineG[(y * Width + x) * 4 + (hy % 2) * 2 + hx % 2];
        }

        /// <summary>The ground of a cell.</summary>
        public Vector4 GroundAt(int x, int y) => InBounds(x, y) ? _bgs[y * Width + x] : Vector4.Zero;

        /// <summary>Sets the ground of a cell, its glyph or its halves kept.</summary>
        public void Ground(int x, int y, Vector4 bg)
        {
            if (InBounds(x, y)) _bgs[y * Width + x] = bg;
        }

        /// <summary>
        /// Takes the map's own glyph off a cell — a line running through a tree — and leaves its
        /// ground. Never a card's: a card is not something a tree is drawn over.
        /// </summary>
        /// <summary>Whether the cell holds only a mark of the ground, which a tree may draw over.</summary>
        public bool IsGround(int x, int y) => InBounds(x, y) && _map._groundOn[y * Width + x];

        /// <summary>Takes a mark of the ground off the cell, if that is all it holds.</summary>
        public void ClearGround(int x, int y)
        {
            if (!IsGround(x, y)) return;
            _glyphs[y * Width + x] = ' ';
            _map._groundOn[y * Width + x] = false;
        }

        /// <summary>Puts a mark of the ground on the cell.</summary>
        public void PutGround(int x, int y, char ch, Vector4 fg)
        {
            if (!InBounds(x, y)) return;
            Put(x, y, ch, fg);
            _map._groundOn[y * Width + x] = true;
        }

        public void Blank(int x, int y)
        {
            if (!InBounds(x, y) || IsCard(x, y)) return;
            _glyphs[y * Width + x] = ' ';
            _map._fineOn[y * Width + x] = false;
        }

        /// <summary>The glyph the map has on a cell: a space where it drew nothing.</summary>
        public char GlyphAt(int x, int y) => InBounds(x, y) ? _glyphs[y * Width + x] : ' ';

        /// <summary>Re-inks what is already on a cell, glyph and ground kept.</summary>
        public void Ink(int x, int y, Vector4 fg)
        {
            if (InBounds(x, y)) _fgs[y * Width + x] = fg;
        }

        /// <summary>
        /// Puts every cell <paramref name="keep"/> does not answer for in the shade: ink and ground
        /// lose their hue and most of their light, the glyphs stand. What is left lit is what the
        /// eye is meant to go to.
        /// </summary>
        public void Shade(Func<int, int, bool> keep, float ink, float ground)
        {
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    if (keep(x, y)) continue;
                    int c = y * Width + x;
                    _fgs[c] = Grey(_fgs[c], ink);
                    _bgs[c] = Grey(_bgs[c], ground);
                    if (_map._fineOn[c])
                        for (int q = 0; q < 4; q++)
                        {
                            _map._fineFg[c * 4 + q] = Grey(_map._fineFg[c * 4 + q], ink);
                            _map._fineBg[c * 4 + q] = Grey(_map._fineBg[c * 4 + q], ground);
                        }
                }

            static Vector4 Grey(Vector4 colour, float light)
            {
                float l = (0.299f * colour.X + 0.587f * colour.Y + 0.114f * colour.Z) * light;
                return new Vector4(l, l, l, colour.W);
            }
        }

        /// <summary>
        /// Casts every cell <paramref name="light"/> answers for (a value of zero or more) into a
        /// dark violet: ink and ground keep their light, times that value, and take the purplish
        /// hue — half cells too, so a card's picture is cast with the rest. A negative value leaves
        /// the cell as it is. The tree of thoughts is drawn over a map in this one hue.
        /// </summary>
        public void Tint(Func<int, int, float> light)
        {
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    float k = light(x, y);
                    if (k < 0) continue;
                    int c = y * Width + x;
                    _fgs[c] = Violet(_fgs[c], k);
                    _bgs[c] = Violet(_bgs[c], k);
                    if (_map._fineOn[c])
                        for (int q = 0; q < 4; q++)
                        {
                            _map._fineFg[c * 4 + q] = Violet(_map._fineFg[c * 4 + q], k);
                            _map._fineBg[c * 4 + q] = Violet(_map._fineBg[c * 4 + q], k);
                        }
                }

            static Vector4 Violet(Vector4 colour, float light)
            {
                float l = (0.299f * colour.X + 0.587f * colour.Y + 0.114f * colour.Z) * light;
                return new Vector4(l * 0.84f, l * 0.62f, l * 1.0f, colour.W);
            }
        }

        /// <summary>Names what stands on a cell, for <see cref="IconAt"/>.</summary>
        public void Hit(int x, int y, object tag)
        {
            if (InBounds(x, y)) _map._iconCells.Add((x, y, tag));
        }
    }

    /// <summary>
    /// What a menu map says of the things remembered in an area: their symbol and how many. An
    /// observation made on a visit is kept with the place (<see cref="ElementMemory"/>), and this is
    /// its mark on the map between visits. Ways are not counted — a way known is a line drawn — and
    /// neither are people, who are not where they were seen. Known is each member's own; the menu
    /// map is the party's, and counts what any of them remembers.
    /// </summary>
    private static string RememberedMark(Scene.Scene scene, Area area)
    {
        int things = area.PointsOfInterest.Count(p => p is not ConnectorPointOfInterest
                                                   && ElementMemory.KeyOf(p) is { } key && ElementMemory.AnybodyKnows(scene, key));
        return things == 0 ? "" : $" {Config.Symbols.MapThing}{things}";
    }

    /// <summary>What draws over the narration's map: the symbols on each card and the trees under it.</summary>
    public interface IMapOverlay
    {
        /// <summary>How many cells at the right of <paramref name="area"/>'s name the overlay will draw on.</summary>
        int BandRoom(Area area);

        /// <summary>How many cells at the left of the first row of <paramref name="area"/>'s name the overlay will draw on.</summary>
        int BandLead(Area area);

        void Paint(MapCanvas canvas);
    }

    /// <summary>The screen cell a canvas cell was last drawn at, or null when it is off the view.</summary>
    public (int X, int Y)? ScreenCellOf(int canvasX, int canvasY)
    {
        var (left, top, w, h) = _shownAt;
        int x = left + canvasX - _viewX, y = top + canvasY - _viewY;
        return x >= left && y >= top && x < left + w && y < top + h ? (x, y) : null;
    }

    /// <summary>The canvas cell of the symbol tagged <paramref name="tag"/> as last painted, or null.</summary>
    public (int X, int Y)? CellOf(Func<object, bool> tag)
    {
        foreach (var (x, y, t) in _iconCells)
            if (tag(t)) return (x, y);
        return null;
    }

    /// <summary>Every symbol the last paint named, with its canvas cell.</summary>
    public IReadOnlyList<(int X, int Y, object Tag)> Symbols => _iconCells;

    /// <summary>Puts a canvas cell in the middle of the view at the next render.</summary>
    public void CentreOnCell(int canvasX, int canvasY)
    {
        _viewX = ClampView(canvasX - _shownAt.W / 2, _canvasW, _shownAt.W);
        _viewY = ClampView(canvasY - _shownAt.H / 2, _canvasH, _shownAt.H);
        _recentre = false;
    }

    // ── Layout ───────────────────────────────────────────────────────────────

    private void Layout(Scene.Scene scene)
    {
        _boxAt.Clear();
        _sectionBoxes.Clear();
        _links.Clear();
        _viewLinks.Clear();
        _netDashed.Clear();
        _netView.Clear();

        var areas = scene.AllAreas;
        var sectionOf = new Dictionary<Area, Section>();
        foreach (var s in scene.Sections)
            foreach (var a in s.Areas)
                sectionOf.TryAdd(a, s);

        // Solid: the area graph, undirected and deduplicated.
        var seen = new HashSet<(Guid, Guid)>();
        foreach (var (from, tos) in scene.AreaGraph)
            foreach (var to in tos)
            {
                var a = scene.GetArea(from);
                var b = scene.GetArea(to);
                if (a == null || b == null || a == b || !sectionOf.ContainsKey(a) || !sectionOf.ContainsKey(b)) continue;
                if (seen.Add(Key(a, b)))
                    _links.Add(new Link { From = a, To = b, Dashed = false, View = false, Kind = ' ',
                                          Key = AreaVisits.LinkKey(a, b) });
            }

        // Dashed: every connector, once (each is listed in both its areas' PoIs).
        var connectorsSeen = new HashSet<ConnectorPointOfInterest>();
        foreach (var area in areas)
            foreach (var c in area.PointsOfInterest.OfType<ConnectorPointOfInterest>())
                if (connectorsSeen.Add(c) && c.AreaA != c.AreaB
                    && sectionOf.ContainsKey(c.AreaA) && sectionOf.ContainsKey(c.AreaB))
                {
                    bool view = c is LandscapePointOfInterest;
                    var link = new Link { From = c.AreaA, To = c.AreaB, Dashed = true, View = view,
                                          Kind = KindLetter(c), Key = c.StableKey };
                    (view ? _viewLinks : _links).Add(link);
                }

        // Weighted undirected links between areas, for placement. Views are left out: a roof sees
        // every outside area, and pulling it towards all of them would place it nowhere in particular.
        var weights = new Dictionary<Area, Dictionary<Area, int>>();
        foreach (var link in _links)
            foreach (var (p, q) in new[] { (link.From, link.To), (link.To, link.From) })
            {
                if (!weights.TryGetValue(p, out var m)) weights[p] = m = new();
                m[q] = m.GetValueOrDefault(q) + 1;
            }
        IReadOnlyDictionary<Area, int> WeightsOf(Area a)
            => weights.TryGetValue(a, out var m) ? m : new Dictionary<Area, int>();

        // 1. Areas on a grid within each section.
        var cellsOf = new Dictionary<Section, Dictionary<Area, (int C, int R)>>();
        foreach (var section in scene.Sections)
        {
            var members = section.Areas.Where(a => sectionOf[a] == section).ToList();
            if (members.Count == 0) continue;
            var placed = PlaceOnGrid(members, a => WeightsOf(a).Where(kv => members.Contains(kv.Key)));
            cellsOf[section] = Normalise(placed);
        }

        // Each section's own size in cells, from its grid.
        var sizeOf = new Dictionary<Section, (int W, int H)>();
        var titleOf = new Dictionary<Section, string>();
        foreach (var (section, cells) in cellsOf)
        {
            int cols = cells.Values.Max(c => c.C) + 1, rows = cells.Values.Max(c => c.R) + 1;
            int innerW = cols * AreaPitchX - (AreaPitchX - BoxW);
            // The narration grows its tree above every card, the first row's too: the panel holds them.
            int innerH = rows * AreaPitchY - (Narration ? 0 : AreaPitchY - BoxH);
            string title = $" {section.DisplayName}{(section.IsInterior ? " · interior" : "")} ";
            int w = Math.Max(innerW + 2 * SectionPadX, title.Length + 6);
            if (title.Length > w - 4) title = title[..(w - 4)];
            titleOf[section] = title;
            sizeOf[section] = (w, innerH + SectionPadTop + SectionPadBottom + 2);
        }

        // 2. Sections on a coarser grid, weighted by the ways between them.
        var sections = cellsOf.Keys.ToList();
        var sectionWeights = new Dictionary<Section, Dictionary<Section, int>>();
        foreach (var s in sections) sectionWeights[s] = new();
        foreach (var (a, m) in weights)
            foreach (var (b, n) in m)
            {
                var sa = sectionOf[a]; var sb = sectionOf[b];
                if (sa == sb || !sectionWeights.ContainsKey(sa) || !sectionWeights.ContainsKey(sb)) continue;
                sectionWeights[sa][sb] = sectionWeights[sa].GetValueOrDefault(sb) + n;
            }
        var slots = Normalise(PlaceOnGrid(sections, s => sectionWeights[s]));

        int slotCols = slots.Values.Max(c => c.C) + 1, slotRows = slots.Values.Max(c => c.R) + 1;
        var colW = new int[slotCols];
        var rowH = new int[slotRows];
        foreach (var (s, (c, r)) in slots)
        {
            colW[c] = Math.Max(colW[c], sizeOf[s].W);
            rowH[r] = Math.Max(rowH[r], sizeOf[s].H);
        }
        var colX = new int[slotCols];
        var rowY = new int[slotRows];
        for (int c = 1; c < slotCols; c++) colX[c] = colX[c - 1] + colW[c - 1] + SectionGapX;
        for (int r = 1; r < slotRows; r++) rowY[r] = rowY[r - 1] + rowH[r - 1] + SectionGapY;

        // 3. Cells to canvas coordinates, each section centred in its slot.
        foreach (var (s, (c, r)) in slots)
        {
            var (w, h) = sizeOf[s];
            int sx = CanvasMargin + colX[c] + (colW[c] - w) / 2;
            int sy = CanvasMargin + rowY[r] + (rowH[r] - h) / 2;
            _sectionBoxes.Add((s, sx, sy, w, h, titleOf[s]));

            var cells = cellsOf[s];
            int cols = cells.Values.Max(v => v.C) + 1;
            int innerW = cols * AreaPitchX - (AreaPitchX - BoxW);
            int ox = sx + (w - innerW) / 2;
            // In the narration the room a tree grows in is above each row of cards: a tree stands on
            // its card and grows up.
            int oy = sy + 1 + SectionPadTop + (Narration ? TreeRoom : 0);
            foreach (var (area, (ac, ar)) in cells)
                _boxAt[area] = (ox + ac * AreaPitchX, oy + ar * AreaPitchY);
        }

        _canvasW = CanvasMargin * 2 + colX[^1] + colW[^1];
        _canvasH = CanvasMargin * 2 + rowY[^1] + rowH[^1];

        // 4. Route every solid and dashed line; views wait for the area stood in.
        _grid = BuildGrid();
        _links.RemoveAll(l => !_boxAt.ContainsKey(l.From) || !_boxAt.ContainsKey(l.To));
        _viewLinks.RemoveAll(l => !_boxAt.ContainsKey(l.From) || !_boxAt.ContainsKey(l.To));
        int failed = RouteAll(_grid, _links, weights);
        _layoutNets = _netDashed.Count;
        foreach (var link in _links) SetPath(_grid, link);
        // A way out is laid for a place only: the two opening phases have none.
        if (scene.Phase == NarrationPhase.Exploration) LayExit(scene);
        PlaceSymbols(_grid, _links);

        Console.WriteLine($"LocationMap: laid out {_boxAt.Count} areas in {_sectionBoxes.Count} sections, " +
                          $"{_links.Count} lines ({failed} unroutable), {_viewLinks.Count} views, canvas {_canvasW}x{_canvasH}");
    }

    /// <summary>The routing grid before any line: boxes, the ring round them, section edges and tabs.</summary>
    private RouteGrid BuildGrid()
    {
        var g = new RouteGrid(_canvasW, _canvasH);
        // A card that is all picture stands in no drawn panel, and nothing is kept off its edges.
        foreach (var (_, sx, sy, sw, sh, title) in PictureOnly ? new() : _sectionBoxes)
        {
            for (int x = sx + 1; x < sx + sw - 1; x++)
            {
                g.Kind[sy * g.W + x] = Cell.HBorder;
                g.Kind[(sy + sh - 1) * g.W + x] = Cell.HBorder;
            }
            for (int y = sy + 1; y < sy + sh - 1; y++)
            {
                g.Kind[y * g.W + sx] = Cell.VBorder;
                g.Kind[y * g.W + sx + sw - 1] = Cell.VBorder;
            }
            foreach (var (x, y) in new[] { (sx, sy), (sx + sw - 1, sy), (sx, sy + sh - 1), (sx + sw - 1, sy + sh - 1) })
                g.Kind[y * g.W + x] = Cell.Hard;
            // The tab, and a cell either side so no line runs flush against the name.
            for (int i = 1; i <= title.Length + 2; i++)
                g.Kind[sy * g.W + sx + i] = Cell.Hard;
        }
        foreach (var (bx, by) in _boxAt.Values)
            for (int y = by - 1; y <= by + BoxH; y++)
                for (int x = bx - 1; x <= bx + BoxW; x++)
                {
                    if (!g.InBounds(x, y)) continue;
                    bool inside = x >= bx && x < bx + BoxW && y >= by && y < by + BoxH;
                    int c = y * g.W + x;
                    if (inside) g.Kind[c] = Cell.Box;
                    else if (g.Kind[c] == Cell.Free) g.Kind[c] = Cell.BesideBox;
                }
        return g;
    }

    /// <summary>
    /// Routes links onto a grid, shortest first, each in the net of its busier end. Returns how many
    /// could not be routed at all.
    /// </summary>
    private int RouteAll(RouteGrid grid, List<Link> links, Dictionary<Area, Dictionary<Area, int>> weights)
    {
        int Degree(Area a) => weights.TryGetValue(a, out var m) ? m.Values.Sum() : 0;
        var nets = new Dictionary<(Area, bool, bool), int>();
        int failed = 0;

        foreach (var link in links.OrderBy(l => Distance(l.From, l.To)))
        {
            // The busier end is the source, so the ways out of a hub share its trunk.
            var (src, dst) = Degree(link.To) > Degree(link.From) ? (link.To, link.From) : (link.From, link.To);
            var key = (src, link.Dashed, link.View);
            if (!nets.TryGetValue(key, out int net))
            {
                net = _netDashed.Count;
                nets[key] = net;
                _netDashed.Add(link.Dashed);
                _netView.Add(link.View);
            }
            if (!Route(grid, link, src, dst, net, relaxed: false) && !Route(grid, link, src, dst, net, relaxed: true))
                failed++;
        }
        return failed;
    }

    private int Distance(Area a, Area b)
    {
        var (ax, ay) = _boxAt[a];
        var (bx, by) = _boxAt[b];
        return Math.Abs(ax - bx) + Math.Abs(ay - by);
    }

    /// <summary>The landscapes from <paramref name="here"/>, routed over a copy of the grid as one net.</summary>
    private void RouteViewsFrom(Area? here)
    {
        _overlayFor = here;
        _overlayLinks.Clear();
        _overlay = _grid.Clone();
        if (here == null) return;
        // Views are drawn from where the party stands, whichever end the connector names first.
        foreach (var view in _viewLinks.Where(v => v.From.Id == here.Id || v.To.Id == here.Id))
        {
            var link = new Link { From = view.From, To = view.To, Dashed = true, View = true,
                                  Kind = view.Kind, Key = view.Key };
            _overlayLinks.Add(link);
        }
        if (_overlayLinks.Count == 0) return;
        // The views' net from the last area stood in goes; the layout's nets stay.
        _netDashed.RemoveRange(_layoutNets, _netDashed.Count - _layoutNets);
        _netView.RemoveRange(_layoutNets, _netView.Count - _layoutNets);
        int net = _netDashed.Count;
        _netDashed.Add(true);
        _netView.Add(true);
        foreach (var link in _overlayLinks.OrderBy(l => Distance(l.From, l.To)))
        {
            var other = link.From.Id == here.Id ? link.To : link.From;
            if (!Route(_overlay, link, here, other, net, relaxed: false))
                Route(_overlay, link, here, other, net, relaxed: true);
        }
        foreach (var link in _overlayLinks) SetPath(_overlay, link);
        PlaceSymbols(_overlay, _overlayLinks);
    }

    // ── Symbols on lines ─────────────────────────────────────────────────────

    // The ways whose line carries a symbol, by the key each is recorded under.
    private readonly Dictionary<string, Link> _waySymbols = new();

    /// <summary>
    /// Whether the map draws a line for the way recorded as <paramref name="key"/> with a stretch of
    /// its own to stand a symbol on. A way that has none — a view, a line that could not be routed —
    /// is shown on its area's card instead.
    /// </summary>
    public bool DrawsWay(Scene.Scene scene, string key)
    {
        if (scene.Sections.Count == 0) return false;
        EnsureLayout(scene);
        return _waySymbols.ContainsKey(key);
    }

    /// <summary>
    /// Chooses, for each line, the cells its symbol stands on and the cell of its letter.
    ///
    /// <para>A symbol goes on a straight stretch only this line uses, so it names one way. Among
    /// those cells the one is kept from which a small tree can hang without covering a card, and
    /// covering as little as may be of the room under a card where that card's own trees hang — tried
    /// below the cell and above it, and the better of the two kept as the side to hang on.</para>
    ///
    /// <para>A short line has one symbol, towards its middle. A long one — across a section, or
    /// between two — would carry it far from both cards, off the view of whoever stands in either:
    /// it has one near each card instead, the same way marked twice until it is observed (its tree
    /// then stays at the end it was observed from). A cell within a tree's reach of another line's
    /// symbol is avoided. A view keeps its letter and gets no symbol: it is looked at from its
    /// area's card.</para>
    /// </summary>
    private void PlaceSymbols(RouteGrid g, List<Link> links)
    {
        if (ReferenceEquals(links, _links)) _waySymbols.Clear();
        var taken = new HashSet<int>(_links.Concat(_overlayLinks).Where(l => !links.Contains(l))
                                           .SelectMany(l => l.Spots.Select(p => p.Y * g.W + p.X).Append(l.Letter)).Where(c => c >= 0));
        // The first way placed between two areas: any other between the same two stands beside it.
        var firstOf = new Dictionary<string, (Link Link, int Others)>();
        foreach (var link in links)
        {
            link.Spots.Clear();
            link.Letter = -1;
            if (link.Net < 0) continue;
            bool Usable(int c) => g.NetB[c] == -1 && g.Kind[c] is Cell.Free or Cell.BesideBox
                                  && !_exitCells.Contains(c) && !taken.Contains(c);

            // Several ways between the same two areas — a stair and a chimney — are one line on the
            // map, and their symbols stand side by side on it: they are looked at as one thing,
            // the mind choosing which, so they belong together and not a stretch apart.
            string pair = AreaVisits.LinkKey(link.From, link.To);
            if (Narration && !link.View && firstOf.TryGetValue(pair, out var first) && first.Link.Spots.Count > 0)
            {
                firstOf[pair] = (first.Link, first.Others + 1);
                Beside(link, first.Link, first.Others + 1, Usable);
                if (link.Spots.Count > 0) continue;
            }

            var own = link.Fresh.Where(Usable).ToList();
            // Two ways between the same two areas — a stair and a chimney — are one line on the
            // map, and the second laid has no cell of its own: it stands on the line they share,
            // apart from the first (the crowding below sees to that).
            if (own.Count == 0 && !link.View) own = link.Path.Where(Usable).ToList();
            var straight = own.Where(c => g.MaskA[c] == Vertical || g.MaskA[c] == Horizontal).ToList();
            if (link.View || !Narration)
            {
                // A menu's map and a view carry the letter alone, in the middle of the stretch.
                if (straight.Count > 0) taken.Add(link.Letter = straight[straight.Count / 2]);
                continue;
            }
            if (straight.Count == 0)
            {
                // Nothing straight: the way stands on a bend.
                if (own.Count > 0) Stand(link, own[own.Count / 2], vertical: false, up: false, near: null);
                if (!firstOf.ContainsKey(pair)) firstOf[pair] = (link, 0);
                continue;
            }

            // The stretch in the order the line runs, from the first card to the second.
            var along = link.Path.Count > 0 ? straight.Where(link.Path.Contains).OrderBy(link.Path.IndexOf).ToList() : straight;
            if (along.Count == 0) along = straight;
            int length = Math.Max(link.Path.Count, along.Count);
            if (length <= LongLine)
                Best(link, along, c => Math.Abs(along.IndexOf(c) - along.Count / 2), near: null);
            else
            {
                int Pos(int c) => link.Path.Count > 0 ? link.Path.IndexOf(c) : along.IndexOf(c);
                var head = along.Where(c => Pos(c) < NearEnd).ToList();
                var tail = along.Where(c => Pos(c) >= length - NearEnd).ToList();
                if (head.Count > 0) Best(link, head, c => Pos(c), link.From);
                if (tail.Count > 0) Best(link, tail, c => length - 1 - Pos(c), link.To);
                // An end whose stretch is another line's too has no cell of its own: the middle serves it.
                if (head.Count == 0 || tail.Count == 0)
                {
                    var rest = along.Where(c => !link.Spots.Any(p => Math.Abs(Pos(c) - Pos(p.Y * g.W + p.X)) < NearEnd)).ToList();
                    if (rest.Count > 0)
                        Best(link, rest, c => Math.Abs(rest.IndexOf(c) - rest.Count / 2), head.Count == 0 ? link.From : link.To);
                }
            }
            if (!firstOf.ContainsKey(pair)) firstOf[pair] = (link, 0);
        }

        // Stands <paramref name="link"/>'s symbol beside each of <paramref name="first"/>'s, the
        // <paramref name="nth"/> along the line they share: a cell between, the same stretch, and
        // its tree on the other side of the line from its neighbour's, so that two observed side
        // by side do not grow into each other.
        void Beside(Link link, Link first, int nth, Func<int, bool> usable)
        {
            var line = first.Path.Count > 0 ? first.Path : first.Cells;
            foreach (var spot in first.Spots.ToList())
            {
                int at = line.IndexOf(spot.Y * g.W + spot.X);
                if (at < 0) continue;
                int want = spot.Vertical ? Vertical : Horizontal;
                foreach (int step in new[] { 2 * nth, -2 * nth })
                {
                    int i = at + step;
                    if (i < 0 || i >= line.Count) continue;
                    int c = line[i];
                    // The same straight stretch: the cell between is on it too.
                    if (g.MaskA[c] != want || g.MaskA[line[at + step / 2]] != want || !usable(c)) continue;
                    Stand(link, c, spot.Vertical, nth % 2 == 1 ? !spot.Up : spot.Up, spot.Near);
                    break;
                }
            }
        }

        // The cheapest of the candidates to hang a tree from, the nearer to where it is wanted first.
        void Best(Link link, List<int> candidates, Func<int, int> distance, Area? near)
        {
            float best = float.MaxValue;
            int cell = -1;
            bool vertical = false, up = false;
            foreach (int c in candidates)
            {
                if (taken.Contains(c)) continue;
                bool v = g.MaskA[c] == Vertical;
                // Two symbols side by side hide each other the moment one grows a tree: the lines
                // are long, so a cell near another line's symbol is a poor one.
                float crowd = 0;
                foreach (int other in taken)
                    if (Math.Abs(other % g.W - c % g.W) <= HangWidth + 1 && Math.Abs(other / g.W - c / g.W) <= HangRows)
                        crowd += Crowding;
                foreach (bool u in new[] { false, true })
                {
                    float cost = HangCost(g, c % g.W, c / g.W, v, u) + crowd + distance(c) * 0.05f;
                    if (cost >= best) continue;
                    best = cost; cell = c; vertical = v; up = u;
                }
            }
            if (cell >= 0) Stand(link, cell, vertical, up, near);
        }

        void Stand(Link link, int cell, bool vertical, bool up, Area? near)
        {
            link.Spots.Add(new WaySpot(cell % g.W, cell / g.W, vertical, up, near));
            taken.Add(cell);
            _waySymbols[link.Key] = link;
        }
    }

    // A line longer than this carries its symbol near each card, within so many cells of it.
    private const int LongLine = 22, NearEnd = 12;
    /// <summary>What standing within a tree's reach of another line's symbol costs a cell: more than covering a few lines, less than covering a card.</summary>
    private const float Crowding = 6f;

    // The room a way's small tree is weighed for: so many cells across, so many rows.
    private const int HangWidth = 6, HangRows = 3;

    /// <summary>
    /// What a tree hung from a symbol at (<paramref name="x"/>, <paramref name="y"/>) would cover:
    /// a card counts most, the canvas's edge next, then another line, then the room under a card —
    /// more the nearer the card, where its own trees begin.
    /// </summary>
    private float HangCost(RouteGrid g, int x, int y, bool vertical, bool up)
    {
        // Beside a line running down: from the symbol's own row. Under one running across: from the next.
        int x0 = vertical ? x + 1 : x;
        int y0 = vertical ? (up ? y - HangRows + 1 : y) : (up ? y - HangRows : y + 1);
        float cost = 0;
        for (int cy = y0; cy < y0 + HangRows; cy++)
            for (int cx = x0; cx < x0 + HangWidth; cx++)
            {
                if (!g.InBounds(cx, cy)) { cost += 3; continue; }
                int c = cy * g.W + cx;
                if (g.Kind[c] == Cell.Box) { cost += 10; continue; }
                if (g.NetA[c] != -1) cost += 1;
                foreach (var (bx, by) in _boxAt.Values)
                    // The room a tree grows in, above the card: nearest the card, where the trunk stands, costs most.
                    if (cx >= bx && cx < bx + BoxW && cy >= by - TreeRoom && cy < by)
                        cost += 2f * (TreeRoom - (by - 1 - cy)) / TreeRoom;
            }
        return cost;
    }

    /// <summary>A routed line's whole run between its cards, for <see cref="Link.Path"/>.</summary>
    private void SetPath(RouteGrid g, Link link)
    {
        link.Path.Clear();
        if (link.Net < 0) return;
        var cells = NetPath(g, link.Net, link.From, link.To);
        if (cells == null) return;
        foreach (var (x, y) in cells)
            if (g.Kind[y * g.W + x] != Cell.Box) link.Path.Add(y * g.W + x);
    }

    /// <summary>Lays the scene out when it is not the one laid out last.</summary>
    private void EnsureLayout(Scene.Scene scene)
    {
        if (ReferenceEquals(scene, _laidOut)) return;
        Layout(scene);
        _laidOut = scene;
        _overlayFor = null;
        _overlay = null;
        _recentre = true;
    }

    // ── Walks ────────────────────────────────────────────────────────────────

    /// <summary>
    /// The cells a walk passes on the map, one step a cell: from the middle of
    /// <paramref name="from"/>'s card, along the line of each way taken (<paramref name="hops"/>, as
    /// <see cref="AreaVisits.Move"/> returns them), into the middle of the next card. A move with no
    /// way the map draws (no walk was found, or the line could not be routed) is a jump: one step from
    /// card to card, rather than a line drawn through whatever lies between. Empty when nothing can be
    /// drawn.
    /// </summary>
    public List<WalkStep> Walk(Scene.Scene scene, Area from, IReadOnlyList<(Area To, string? Link)> hops)
    {
        var steps = new List<WalkStep>();
        if (scene.Sections.Count == 0) return steps;
        EnsureLayout(scene);
        if (!_boxAt.ContainsKey(from)) return steps;

        var a = from;
        steps.Add(new WalkStep(Middle(a).X, Middle(a).Y, a, -1));
        for (int hop = 0; hop < hops.Count; hop++)
        {
            var (to, key) = hops[hop];
            if (!_boxAt.ContainsKey(to)) continue;
            var cells = (key == null ? null : AlongLine(a, to, key)) ?? new List<(int X, int Y)> { Middle(a), Middle(to) };
            var (tx, ty) = _boxAt[to];
            foreach (var (x, y) in cells.Skip(1))
            {
                bool inside = x >= tx && x < tx + BoxW && y >= ty && y < ty + BoxH;
                steps.Add(new WalkStep(x, y, inside ? to : a, hop));
            }
            a = to;
        }
        // Views are routed for the area stood in: leave the overlay to be routed afresh.
        _overlayFor = null;
        _overlay = null;
        return steps;
    }

    // ── The way in and out ───────────────────────────────────────────────────

    /// <summary>
    /// Where the location is left and entered: the glyph a fight arena's exit uses, just beside the
    /// card of the area the location is entered by, with a short line from it.
    /// </summary>
    public const char ExitGlyph = '⎆';   // ⎆

    private static readonly Vector4 ExitInk     = Config.Colors.GoldYellow;
    private static readonly Vector4 ExitInkDim  = new(0.44f, 0.36f, 0.06f, 1f);
    private static readonly Vector4 ExitGround  = new(0.16f, 0.11f, 0.0f, 1f);
    private static readonly Vector4 ExitLine    = new(0.62f, 0.50f, 0.10f, 1f);
    private const int ExitBlinkMs = 400;

    /// <summary>The area the location is entered by, as the layout found it.</summary>
    private Area? _entryArea;

    /// <summary>The way out, cell by cell: from the entry card's middle to the exit glyph, both included.</summary>
    private readonly List<(int X, int Y)> _exitPath = new();

    /// <summary>The way out's line cells outside the card, by canvas index, for the pointer's label.</summary>
    private readonly HashSet<int> _exitCells = new();

    /// <summary>The canvas cell of the exit glyph, or null when no way out could be laid.</summary>
    private (int X, int Y)? ExitCell => _exitPath.Count > 1 ? _exitPath[^1] : null;

    /// <summary>The exit glyph's canvas cell for <paramref name="scene"/>, laying it out first; null when it has none.</summary>
    public (int X, int Y)? ExitCellOf(Scene.Scene scene)
    {
        if (scene.Sections.Count == 0) return null;
        EnsureLayout(scene);
        return ExitCell;
    }

    /// <summary>The area the location is entered and left by, as the map has it.</summary>
    public Area? EntryAreaOf(Scene.Scene scene)
    {
        if (scene.Sections.Count == 0) return null;
        EnsureLayout(scene);
        return _entryArea;
    }

    /// <summary>
    /// Lays the way out: the shortest run on the grid from the middle of the entry card to the first
    /// open cell beside it (level with the card or below, on no line and touching none), so the way
    /// out is found at a glance and reached at once; to the margin round the canvas, outside every
    /// section, only where no such cell exists. It crosses a section's edge straight, crosses a
    /// line straight over and never runs along one, and turns as little as it can — the same rules
    /// the lines keep, so it reads as one more of them. Nothing is laid when no such run exists.
    /// </summary>
    private void LayExit(Scene.Scene scene)
    {
        _exitPath.Clear();
        _exitCells.Clear();
        _entryArea = Scene.SceneSyntheticGraphFactory.ResolveEntryArea(scene);
        if (_entryArea == null || !_boxAt.TryGetValue(_entryArea, out var box)) return;

        var g = _grid;
        int w = g.W, h = g.H;
        bool OwnBox(int x, int y) => x >= box.X && x < box.X + BoxW && y >= box.Y && y < box.Y + BoxH;
        bool Margin(int x, int y) => x == 1 || y == 1 || x == w - 2 || y == h - 2;
        // The way out stands beside the entry card, so it is found at a glance and reached at once:
        // the first open cell off the card's ring, level with the card or below it — never above,
        // where the tree grows — on no line and touching none.
        bool Beside(int x, int y)
        {
            if (y < box.Y || OwnBoxRing(x, y)) return false;
            if (x < 1 || y < 1 || x > w - 2 || y > h - 2) return false;
            int c = y * w + x;
            if (g.Kind[c] != Cell.Free || g.NetA[c] != -1) return false;
            for (int d = 0; d < 4; d++)
                if (g.InBounds(x + DX[d], y + DY[d]) && g.NetA[(y + DY[d]) * w + x + DX[d]] != -1) return false;
            return true;
        }

        // Dijkstra over (cell, direction entered by): turning and crossing are charged, so the state
        // has to know which way it came.
        int states = w * h * 4;
        var dist = new float[states];
        var parent = new int[states];
        var (mx, my) = Middle(_entryArea);

        int found = Search(Beside);
        bool beside = found >= 0;
        if (!beside) found = Search(Margin);
        if (found < 0)
        {
            Console.WriteLine($"LocationMap: no way out could be laid from '{_entryArea.DisplayName}'");
            return;
        }

        var cells = new List<(int X, int Y)>();
        for (int st = found; st >= 0; st = parent[st])
        {
            int c = st / 4;
            if (cells.Count == 0 || cells[^1] != (c % w, c / w)) cells.Add((c % w, c / w));
        }
        cells.Reverse();
        _exitPath.AddRange(cells);
        foreach (var (x, y) in cells)
            if (!OwnBox(x, y)) _exitCells.Add(y * w + x);
        Console.WriteLine($"LocationMap: way out laid {(beside ? "beside" : "to the margin from")} '{_entryArea.DisplayName}' "
                        + $"at ({cells[^1].X},{cells[^1].Y}), card at ({box.X},{box.Y}) {BoxW}x{BoxH}, {_exitCells.Count} cell(s) of line");

        // Laid on the grid as a net of its own, so the views routed later cross it as they cross any
        // line rather than run along it.
        int net = _netDashed.Count;
        _netDashed.Add(false);
        _netView.Add(false);
        for (int i = 0; i < cells.Count; i++)
        {
            var (x, y) = cells[i];
            if (OwnBox(x, y)) continue;
            int bits = 0;
            foreach (int j in new[] { i - 1, i + 1 })
            {
                if (j < 0 || j >= cells.Count) continue;
                for (int d = 0; d < 4; d++)
                    if (cells[j].X == x + DX[d] && cells[j].Y == y + DY[d]) bits |= 1 << d;
            }
            g.Add(y * w + x, net, bits);
        }
        _layoutNets = _netDashed.Count;

        bool OwnBoxRing(int x, int y) => x >= box.X - 1 && x <= box.X + BoxW && y >= box.Y - 1 && y <= box.Y + BoxH;

        int Search(Func<int, int, bool> goal)
        {
            Array.Fill(dist, float.MaxValue);
            Array.Fill(parent, -1);
            var queue = new PriorityQueue<int, float>();
            for (int d = 0; d < 4; d++)
            {
                int st = (my * w + mx) * 4 + d;
                dist[st] = 0;
                queue.Enqueue(st, 0);
            }

            int hit = -1;
            while (queue.TryDequeue(out int st, out float cost))
            {
                if (cost > dist[st]) continue;
                int c = st / 4, dir = st % 4, x = c % w, y = c / w;
                if (!OwnBox(x, y) && goal(x, y)) { hit = st; break; }
                // A line crossed is crossed straight over: no turn on it.
                bool onLine = !OwnBox(x, y) && g.NetA[c] != -1;
                for (int d = 0; d < 4; d++)
                {
                    if (onLine && d != dir) continue;
                    if (d == (dir + 2) % 4 && cost > 0) continue;
                    int nx = x + DX[d], ny = y + DY[d];
                    if (!g.InBounds(nx, ny)) continue;
                    int nc = ny * w + nx;
                    float step = 1f;
                    if (!OwnBox(nx, ny))
                    {
                        bool vertical = d is N or S;
                        switch (g.Kind[nc])
                        {
                            case Cell.Box:
                            case Cell.Hard:
                                continue;
                            case Cell.HBorder when !vertical:
                            case Cell.VBorder when vertical:
                                continue;
                            case Cell.HBorder:
                            case Cell.VBorder:
                                step += CrossBorderCost;
                                break;
                            case Cell.BesideBox:
                                if (!OwnBoxRing(nx, ny)) step += BesideBoxCost;
                                break;
                        }
                        if (g.NetA[nc] != -1)
                        {
                            // Only straight over a single straight line.
                            int across = vertical ? Horizontal : Vertical;
                            if (g.NetB[nc] != -1 || g.MaskA[nc] != across) continue;
                            step += CrossLineCost;
                        }
                    }
                    if (cost > 0 && d != dir) step += TurnCost;
                    int ns = nc * 4 + d;
                    float nd = cost + step;
                    if (nd < dist[ns])
                    {
                        dist[ns] = nd;
                        parent[ns] = st;
                        queue.Enqueue(ns, nd);
                    }
                }
            }
            return hit;
        }
    }

    /// <summary>The way out's line and the blinking exit glyph at its end.</summary>
    private void PaintExit(Action<int, int, char, Vector4, Vector4?> put)
    {
        if (ExitCell is not { } exit) return;
        for (int i = 0; i < _exitPath.Count - 1; i++)
        {
            var (x, y) = _exitPath[i];
            int c = y * _canvasW + x;
            if (!_exitCells.Contains(c)) continue;
            int mask = 0;
            foreach (int j in new[] { i - 1, i + 1 })
            {
                if (j < 0) continue;
                var (ox, oy) = _exitPath[j];
                for (int d = 0; d < 4; d++)
                    if (ox == x + DX[d] && oy == y + DY[d]) mask |= 1 << d;
            }
            // A line already there is crossed: the crossing glyph, in the way out's colour.
            var grid = _overlay ?? _grid;
            char glyph = grid.NetB[c] != -1 ? (Narration ? '┼' : '╋') : Narration ? RoadGlyph(mask, 0) : LineGlyph(mask, dashed: false);
            put(x, y, glyph, ExitLine, null);
        }
        bool lit = Environment.TickCount64 / ExitBlinkMs % 2 == 0;
        put(exit.X, exit.Y, ExitGlyph, lit ? ExitInk : ExitInkDim, ExitGround);
    }

    /// <summary>
    /// The party coming in: from the exit glyph along the way in to the middle of the entry card.
    /// Empty when the map has no way out laid, or <paramref name="entry"/> is not the area it starts from.
    /// </summary>
    public List<WalkStep> WalkIn(Scene.Scene scene, Area entry)
    {
        var steps = new List<WalkStep>();
        if (scene.Sections.Count == 0) return steps;
        EnsureLayout(scene);
        if (ExitCell == null || _entryArea == null || entry.Id != _entryArea.Id) return steps;
        for (int i = _exitPath.Count - 1; i >= 0; i--)
            steps.Add(new WalkStep(_exitPath[i].X, _exitPath[i].Y, entry, -1));
        return steps;
    }

    /// <summary>
    /// The party leaving: from <paramref name="from"/> along <paramref name="hops"/> (as
    /// <see cref="Walk"/> takes them) and on from the entry card out to the exit glyph. When the walk
    /// does not end on the entry card (no known way to it), the last step is a jump to the glyph.
    /// Empty when the map has no way out laid.
    /// </summary>
    public List<WalkStep> WalkOut(Scene.Scene scene, Area from, IReadOnlyList<(Area To, string? Link)> hops)
    {
        if (scene.Sections.Count == 0) return new();
        EnsureLayout(scene);
        if (ExitCell is not { } exit || _entryArea == null || !_boxAt.ContainsKey(from)) return new();
        var steps = hops.Count > 0 ? Walk(scene, from, hops) : new List<WalkStep>();
        if (steps.Count == 0) steps.Add(new WalkStep(Middle(from).X, Middle(from).Y, from, -1));
        var last = steps[^1];
        if (last.Here.Id == _entryArea.Id)
            foreach (var (x, y) in _exitPath.Skip(1))
                steps.Add(new WalkStep(x, y, last.Here, last.Hop));
        else
            steps.Add(new WalkStep(exit.X, exit.Y, last.Here, last.Hop));
        return steps;
    }

    /// <summary>Towards white by <paramref name="k"/> (towards black when negative).</summary>
    private static Vector4 Lift(Vector4 c, float k)
        => k >= 0 ? new(c.X + (1 - c.X) * k, c.Y + (1 - c.Y) * k, c.Z + (1 - c.Z) * k, 1f)
                  : Shade(c, 1 + k);

    // Where the map was last drawn on screen, for hit-testing a card: panel left, map top, size.
    private (int Left, int Top, int W, int H) _shownAt;

    /// <summary>The area whose card is under screen cell (<paramref name="x"/>, <paramref name="y"/>) as last drawn, or null.</summary>
    public Area? AreaAt(int x, int y)
    {
        var (left, top, w, h) = _shownAt;
        if (x < left || y < top || x >= left + w || y >= top + h) return null;
        int cx = _viewX + x - left, cy = _viewY + y - top;
        foreach (var (area, (bx, by)) in _boxAt)
            if (cx >= bx && cx < bx + BoxW && cy >= by && cy < by + BoxH) return area;
        return null;
    }

    /// <summary>The tag of the routine icon under screen cell (<paramref name="x"/>, <paramref name="y"/>) as last drawn, or null.</summary>
    public object? IconAt(int x, int y)
    {
        var (left, top, w, h) = _shownAt;
        if (x < left || y < top || x >= left + w || y >= top + h) return null;
        int cx = _viewX + x - left, cy = _viewY + y - top;
        foreach (var (ix, iy, tag) in _iconCells)
            if (ix == cx && iy == cy) return tag;
        return null;
    }

    /// <summary>
    /// What is under screen cell (<paramref name="x"/>, <paramref name="y"/>) as last drawn, in a few
    /// words, or null over bare canvas. An icon is the caller's to name (<paramref name="iconLabel"/>,
    /// handed its tag); the pad, a card and a line are named here. The narration tags the way out
    /// as a symbol of its own, so it names it too (LEAVE or RUNAWAY), and names a card a click
    /// would walk to (<paramref name="areaLabel"/>, null for any other card). With
    /// <paramref name="cardLabels"/> off a card names nothing (the childhood's memory card).
    /// </summary>
    public HoverLabel? LabelAt(int x, int y, Func<object, HoverLabel?>? iconLabel = null,
                               Func<Area, HoverLabel?>? areaLabel = null, bool cardLabels = true)
    {
        switch (ArrowAt(x, y))
        {
            case PadArrow.Up:     return new("pan up", true);
            case PadArrow.Down:   return new("pan down", true);
            case PadArrow.Left:   return new("pan left", true);
            case PadArrow.Right:  return new("pan right", true);
            case PadArrow.Centre: return new("centre the map", true);
        }
        var (left, top, w, h) = _shownAt;
        if (x < left || y < top || x >= left + w || y >= top + h) return null;
        if (IconAt(x, y) is { } tag) return iconLabel?.Invoke(tag);
        if (AreaAt(x, y) is { } area) return cardLabels ? areaLabel?.Invoke(area) ?? AreaLabel(area) : null;
        int cx = _viewX + x - left, cy = _viewY + y - top;
        if (cx < 0 || cy < 0 || cx >= _canvasW || cy >= _canvasH) return null;
        int c = cy * _canvasW + cx;
        if (ExitCell is { } exit && exit.X == cx && exit.Y == cy)
            return new("the way out of this place", false);
        if (_exitCells.Contains(c)) return new($"the way in: {_entryArea?.DisplayName}", false);
        return c < _lineAt.Length && _lineAt[c] is { } link ? LinkLabel(link) : null;
    }

    /// <summary>Whose ground a card names. A protected floor says when its master has given leave.</summary>
    private static string TenureLabel(Scene.Scene? scene, Area area)
        => area.IsPrivate ? "private"
         : area.IsWild ? "wild"
         : !area.IsProtected ? "public"
         : scene?.SectionOf(area) is { } section && Narrative.Crafting.CraftingAccess.IsAuthorized(scene, section) ? "authorized"
         : "protected";

    private HoverLabel AreaLabel(Area area)
    {
        var known = _paintedKnown.TryGetValue(area, out var k) ? k : Known.Unknown;
        if (known == Known.Unknown) return new("an unknown area", false);
        string tenure = TenureLabel(_laidOut, area);
        string state = _paintedHere != null && area.Id == _paintedHere.Id ? "you are here"
                     : "visited";
        return new($"{area.DisplayName} · {tenure} · {state}", false);
    }

    private HoverLabel LinkLabel(Link link)
    {
        var known = _paintedLinkKnown.TryGetValue(link, out var k) ? k : Known.Unknown;
        if (known == Known.Unknown) return new("an unknown way", false);
        string Name(Area a) => _paintedKnown.TryGetValue(a, out var ak) && ak != Known.Unknown ? a.DisplayName : "???";
        string what = link.View ? $"view from {Name(link.From)} over {Name(link.To)}"
                    : $"{KindName(link.Kind)}: {Name(link.From)} – {Name(link.To)}";
        return new(known == Known.Seen ? $"{what} · seen" : what, false);
    }

    /// <summary>A line's letter in words; a solid line (no letter) joins neighbours.</summary>
    private static string KindName(char kind) => kind switch
    {
        'D' => "door",
        'S' => "stair",
        'P' => "path",
        'C' => "cliff",
        'W' => "water crossing",
        'X' => "crossing",
        '^' => "scale",
        'I' => "slip-in",
        'V' => "view",
        ' ' => "adjacent",
        _   => "way",
    };

    /// <summary>The label's ground when a click acts on what it names, and when it only tells.</summary>
    private static Vector4 LabelClickBg => Config.ExplorationPopup.LocationNameBackgroundColor;
    private static Vector4 LabelInfoBg  => Config.Colors.DarkGray40;

    /// <summary>
    /// Puts <paramref name="label"/> in the mouse-following popup, as the world map's location name is,
    /// but lifted just above the pointer so it does not hide the cell it names. Null clears the popup.
    /// </summary>
    public static void ShowLabel(PopupTerminalHUD popup, HoverLabel? label)
    {
        popup.Clear();
        if (label is not { } l) return;
        string text = $" {l.Text} ";
        if (text.Length > popup.Width) text = text[..(popup.Width - 2)] + "… ";
        popup.LiftCells = 1.5f;
        popup.DrawCenteredText(popup.Height / 2, text, DarkText, l.Clickable ? LabelClickBg : LabelInfoBg);
    }

    /// <summary>Puts <paramref name="area"/>'s card in the view at the next render, when it is not in it already.</summary>
    public void Reveal(Area area)
    {
        if (ScreenCellOf(area) == null) CentreOn(area);
    }

    /// <summary>The screen cell of <paramref name="area"/>'s card middle as last drawn, or null when it is off the view.</summary>
    public (int X, int Y)? ScreenCellOf(Area area)
    {
        if (!_boxAt.ContainsKey(area)) return null;
        var (mx, my) = Middle(area);
        var (left, top, w, h) = _shownAt;
        int x = left + mx - _viewX, y = top + my - _viewY;
        return x >= left && y >= top && x < left + w && y < top + h ? (x, y) : null;
    }

    /// <summary>Puts <paramref name="area"/>'s card in the middle of the view at the next render.</summary>
    public void CentreOn(Area area)
    {
        if (!_boxAt.ContainsKey(area)) return;
        var (mx, my) = Middle(area);
        _viewX = ClampView(mx - _shownAt.W / 2, _canvasW, _shownAt.W);
        _viewY = ClampView(my - _shownAt.H / 2, _canvasH, _shownAt.H);
    }

    private (int X, int Y) Middle(Area area)
    {
        var (bx, by) = _boxAt[area];
        return (bx + BoxW / 2, by + BoxH / 2);
    }

    /// <summary>
    /// The shortest way from <paramref name="a"/>'s middle to <paramref name="b"/>'s along the line
    /// recorded as <paramref name="key"/>: across the two cards, and along every cell of the line's net
    /// by the sides the line uses. Null when the map has no such line.
    /// </summary>
    private List<(int X, int Y)>? AlongLine(Area a, Area b, string key)
    {
        RouteGrid g = _grid;
        var link = _links.FirstOrDefault(l => l.Key == key && Joins(l, a, b));
        if (link == null && _viewLinks.Any(l => l.Key == key && Joins(l, a, b)))
        {
            RouteViewsFrom(a);
            g = _overlay!;
            link = _overlayLinks.FirstOrDefault(l => l.Key == key);
        }
        if (link == null || link.Net < 0) return null;
        return NetPath(g, link.Net, a, b);
    }

    /// <summary>
    /// The shortest way from <paramref name="a"/>'s middle to <paramref name="b"/>'s over the cells of
    /// <paramref name="net"/>, by the sides its lines use, and across the two cards. Null when the net
    /// does not join them.
    /// </summary>
    private List<(int X, int Y)>? NetPath(RouteGrid g, int net, Area a, Area b)
    {
        int Mask(int c) => g.NetA[c] == net ? g.MaskA[c] : g.NetB[c] == net ? g.MaskB[c] : 0;
        bool InBox(Area area, int x, int y)
        {
            var (bx, by) = _boxAt[area];
            return x >= bx && x < bx + BoxW && y >= by && y < by + BoxH;
        }

        var (sx, sy) = Middle(a);
        var (gx, gy) = Middle(b);
        int start = sy * g.W + sx, goal = gy * g.W + gx;
        var cameFrom = new Dictionary<int, int> { [start] = -1 };
        var queue = new Queue<int>();
        queue.Enqueue(start);
        while (queue.Count > 0 && !cameFrom.ContainsKey(goal))
        {
            int c = queue.Dequeue();
            int x = c % g.W, y = c / g.W;
            bool inA = InBox(a, x, y), inB = InBox(b, x, y);
            for (int d = 0; d < 4; d++)
            {
                int nx = x + DX[d], ny = y + DY[d];
                if (!g.InBounds(nx, ny)) continue;
                int nc = ny * g.W + nx;
                if (cameFrom.ContainsKey(nc)) continue;
                bool nA = InBox(a, nx, ny), nB = InBox(b, nx, ny);
                bool ok;
                if (inA || inB)
                    // Across the card, or out of it onto the line's stub.
                    ok = (inA && nA) || (inB && nB) || (Mask(nc) & (1 << ((d + 2) % 4))) != 0;
                else
                    // Along the line by a side it uses, onward or into a card.
                    ok = (Mask(c) & (1 << d)) != 0
                         && (nA || nB || (Mask(nc) & (1 << ((d + 2) % 4))) != 0);
                if (!ok) continue;
                cameFrom[nc] = c;
                queue.Enqueue(nc);
            }
        }
        if (!cameFrom.ContainsKey(goal)) return null;

        var path = new List<(int, int)>();
        for (int c = goal; c != -1; c = cameFrom[c]) path.Add((c % g.W, c / g.W));
        path.Reverse();
        return path;
    }

    private static bool Joins(Link l, Area a, Area b)
        => (l.From == a && l.To == b) || (l.From == b && l.To == a);

    // ── Routing ──────────────────────────────────────────────────────────────

    /// <summary>The cells a line may leave or reach a box by: beside each side, off its corners.</summary>
    private IEnumerable<(int Cell, int IntoBox, float Cost)> Ports(RouteGrid g, Area area)
    {
        var (bx, by) = _boxAt[area];
        int midX = bx + BoxW / 2, midY = by + BoxH / 2;
        for (int x = bx + 2; x <= bx + BoxW - 3; x++)
        {
            float off = Math.Abs(x - midX) * PortOffCentreCost;
            // In the narration the middle of a card's top is where its tree's trunk stands.
            if (g.InBounds(x, by - 1) && !(Narration && Math.Abs(x - midX) <= 2)) yield return ((by - 1) * g.W + x, S, off);
            if (g.InBounds(x, by + BoxH)) yield return ((by + BoxH) * g.W + x, N, off);
        }
        for (int y = by + 1; y <= by + BoxH - 2; y++)
        {
            float off = Math.Abs(y - midY) * PortOffCentreCost;
            if (g.InBounds(bx - 1, y))    yield return (y * g.W + bx - 1, E, off);
            if (g.InBounds(bx + BoxW, y)) yield return (y * g.W + bx + BoxW, W, off);
        }
    }

    /// <summary>Whether a line of <paramref name="net"/> may only pass straight through this cell.</summary>
    private static bool PassStraight(RouteGrid g, int c, int net)
        => g.Kind[c] is Cell.HBorder or Cell.VBorder
        || (g.NetA[c] != -1 && g.NetA[c] != net)
        || g.NetB[c] != -1;

    /// <summary>What it costs a line of <paramref name="net"/> to step into a cell going <paramref name="d"/>, or null.</summary>
    private static float? EnterCost(RouteGrid g, int c, int d, int net, bool relaxed)
    {
        bool vertical = d is N or S;
        float cost = 1f;
        switch (g.Kind[c])
        {
            case Cell.Box: case Cell.Hard: return null;
            case Cell.HBorder: if (!vertical) return null; cost += CrossBorderCost; break;
            case Cell.VBorder: if (vertical) return null; cost += CrossBorderCost; break;
            case Cell.BesideBox: cost += BesideBoxCost; break;
        }

        if (g.NetA[c] == -1) return cost;
        if (g.NetA[c] == net && g.NetB[c] == -1) return g.Kind[c] is Cell.HBorder or Cell.VBorder ? cost : SharedNetCost;
        // Another net: crossed straight over a straight run of it, on open ground.
        if (g.NetB[c] == -1 && g.Kind[c] is Cell.Free or Cell.BesideBox
            && g.MaskA[c] == (vertical ? Horizontal : Vertical))
            return cost + CrossLineCost;
        return relaxed ? cost + RelaxedOverlapCost : null;
    }

    /// <summary>
    /// A* from <paramref name="src"/>'s ports (and every cell its net already holds) to
    /// <paramref name="dst"/>'s ports, over states of (cell, direction arrived in). Lays the line on
    /// the grid and returns true, or returns false and lays nothing.
    /// </summary>
    private bool Route(RouteGrid g, Link link, Area src, Area dst, int net, bool relaxed)
    {
        int cells = g.W * g.H, states = cells * 5;
        if (_g.Length < states)
        {
            _g = new float[states];
            _parent = new int[states];
            _stamp = new int[states];
            _stampNow = 0;
        }
        _stampNow++;

        var (dx0, dy0) = _boxAt[dst];
        int rx0 = dx0 - 1, rx1 = dx0 + BoxW, ry0 = dy0 - 1, ry1 = dy0 + BoxH;
        float Heuristic(int c)
        {
            int x = c % g.W, y = c / g.W;
            return Math.Max(0, Math.Max(rx0 - x, x - rx1)) + Math.Max(0, Math.Max(ry0 - y, y - ry1));
        }

        bool Usable(int c) => g.Kind[c] is Cell.Free or Cell.BesideBox
                           && (g.NetA[c] == -1 || (g.NetA[c] == net && g.NetB[c] == -1));

        var goals = new Dictionary<int, (int IntoBox, float Cost)>();
        foreach (var (c, into, cost) in Ports(g, dst))
            if (Usable(c)) goals.TryAdd(c, (into, cost));
        if (goals.Count == 0) return false;

        var open = new PriorityQueue<int, float>();
        var startInto = new Dictionary<int, int>();
        void Seed(int c, float cost, int into)
        {
            int st = c * 5 + 4;
            if (_stamp[st] == _stampNow && _g[st] <= cost) return;
            _stamp[st] = _stampNow; _g[st] = cost; _parent[st] = -1;
            if (into >= 0) startInto[c] = into; else startInto.Remove(c);
            open.Enqueue(st, cost + Heuristic(c));
        }
        foreach (var (c, into, cost) in Ports(g, src))
            if (Usable(c)) Seed(c, cost, into);
        // A branch may leave the net's trunk anywhere on open ground.
        for (int c = 0; c < cells; c++)
            if (g.NetA[c] == net && g.NetB[c] == -1 && g.Kind[c] is Cell.Free or Cell.BesideBox)
                Seed(c, 0f, -1);

        int found = -1;
        while (open.Count > 0)
        {
            int st = open.Dequeue();
            int c = st / 5, from = st % 5;
            float gc = _g[st];

            if (goals.ContainsKey(c) && from != 4) { found = st; break; }
            if (goals.ContainsKey(c) && from == 4 && !startInto.ContainsKey(c)) { found = st; break; }

            bool straightOnly = from != 4 && PassStraight(g, c, net);
            int x = c % g.W, y = c / g.W;
            for (int d = 0; d < 4; d++)
            {
                if (from != 4 && d == (from + 2) % 4) continue;          // no doubling back
                if (straightOnly && d != from) continue;
                int nx = x + DX[d], ny = y + DY[d];
                if (!g.InBounds(nx, ny)) continue;
                int nc = ny * g.W + nx;
                float? step = EnterCost(g, nc, d, net, relaxed);
                if (step == null) continue;
                float ng = gc + step.Value + (from != 4 && d != from ? TurnCost : 0f);
                if (goals.TryGetValue(nc, out var goal)) ng += goal.Cost;
                int ns = nc * 5 + d;
                if (_stamp[ns] == _stampNow && _g[ns] <= ng) continue;
                _stamp[ns] = _stampNow; _g[ns] = ng; _parent[ns] = st;
                open.Enqueue(ns, ng + Heuristic(nc));
            }
        }
        if (found < 0) return false;

        // Walk back, then lay the line: each step joins the two cells' facing sides.
        var path = new List<int>();
        for (int st = found; st >= 0; st = _parent[st]) path.Add(st);
        path.Reverse();

        int first = path[0] / 5, last = path[^1] / 5;
        if (startInto.TryGetValue(first, out int outInto)) Stub(first, outInto);
        for (int i = 1; i < path.Count; i++)
        {
            int prev = path[i - 1] / 5, cur = path[i] / 5, d = path[i] % 5;
            Lay(prev, 1 << d);
            Lay(cur, 1 << ((d + 2) % 4));
        }
        Stub(last, goals[last].IntoBox);
        link.Net = net;
        return true;

        void Lay(int c, int bits)
        {
            if (g.Add(c, net, bits)) link.Fresh.Add(c);
            link.Cells.Add(c);
        }
        // The last half-step, from the cell beside the box to its edge.
        void Stub(int c, int into) => Lay(c, 1 << into);
    }

    // ── Placement ────────────────────────────────────────────────────────────

    private static (Guid, Guid) Key(Area a, Area b)
        => a.Id.CompareTo(b.Id) < 0 ? (a.Id, b.Id) : (b.Id, a.Id);

    /// <summary>The letter on a connector's line, by its type; <see cref="KindName"/> says it in words.</summary>
    /// <summary>
    /// The letter a connector is known by on a map: D a door, S a stair, P a path, C a cliff, W a
    /// water crossing, X a crossing, ^ a scale, I a slip-in, V a view. The menu maps badge a line
    /// with it; the narration's map draws the way's symbol as it once the way is known.
    /// </summary>
    public static char KindLetter(ConnectorPointOfInterest c) => c switch
    {
        DoorPointOfInterest          => 'D',
        StairPointOfInterest         => 'S',
        PathPointOfInterest          => 'P',
        CliffPointOfInterest         => 'C',
        WaterCrossingPointOfInterest => 'W',
        CrossingPointOfInterest      => 'X',
        ScalePointOfInterest         => '^',
        SlipIntoPointOfInterest      => 'I',
        LandscapePointOfInterest     => 'V',
        _                            => '?',
    };

    /// <summary>
    /// Places nodes on an unbounded integer grid, each in the free cell nearest the neighbours
    /// already placed (squared distance, weighted by how many ways join them), so an orthogonal
    /// neighbour is preferred to a diagonal one. Order is breadth-first from the best-connected node,
    /// so each node mostly arrives with a neighbour already down. Deterministic: ties go to the
    /// first candidate in a fixed scan order, and the inputs are iterated in the scene's own order.
    /// </summary>
    private static Dictionary<T, (int C, int R)> PlaceOnGrid<T>(
        List<T> nodes, Func<T, IEnumerable<KeyValuePair<T, int>>> neighbours) where T : notnull
    {
        var order = new List<T>();
        var queued = new HashSet<T>();
        foreach (var start in nodes.OrderByDescending(n => neighbours(n).Sum(kv => kv.Value)))
        {
            if (!queued.Add(start)) continue;
            var queue = new Queue<T>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var n = queue.Dequeue();
                order.Add(n);
                foreach (var (m, _) in neighbours(n).OrderByDescending(kv => kv.Value))
                    if (nodes.Contains(m) && queued.Add(m)) queue.Enqueue(m);
            }
        }

        var at = new Dictionary<T, (int C, int R)>();
        var taken = new HashSet<(int, int)>();
        foreach (var n in order)
        {
            if (at.Count == 0) { at[n] = (0, 0); taken.Add((0, 0)); continue; }

            int minC = at.Values.Min(p => p.C) - 1, maxC = at.Values.Max(p => p.C) + 1;
            int minR = at.Values.Min(p => p.R) - 1, maxR = at.Values.Max(p => p.R) + 1;
            var placedNeighbours = neighbours(n).Where(kv => at.ContainsKey(kv.Key))
                                                .Select(kv => (Pos: at[kv.Key], W: kv.Value)).ToList();

            (int C, int R) best = default;
            double bestCost = double.MaxValue;
            for (int r = minR; r <= maxR; r++)
                for (int c = minC; c <= maxC; c++)
                {
                    if (taken.Contains((c, r))) continue;
                    double cost;
                    if (placedNeighbours.Count > 0)
                        cost = placedNeighbours.Sum(p => p.W * (Sq(c - p.Pos.C) + Sq(r - p.Pos.R)));
                    else
                        // Unconnected: anywhere touching the rest, nearest the middle.
                        cost = 1000 + Sq(c) + Sq(r);
                    // Keep the whole compact, and a little wider than tall, since the panel is.
                    cost += 0.01 * (Sq(c) + 2 * Sq(r));
                    if (cost < bestCost) { bestCost = cost; best = (c, r); }
                }
            at[n] = best;
            taken.Add(best);
        }
        return at;

        static double Sq(int v) => (double)v * v;
    }

    private static Dictionary<T, (int C, int R)> Normalise<T>(Dictionary<T, (int C, int R)> cells) where T : notnull
    {
        int minC = cells.Values.Min(p => p.C), minR = cells.Values.Min(p => p.R);
        return cells.ToDictionary(kv => kv.Key, kv => (kv.Value.C - minC, kv.Value.R - minR));
    }
}
