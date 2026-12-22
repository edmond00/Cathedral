using System.Text;
using OpenTK.Mathematics;

namespace Cathedral.Game.Creation;

/// <summary>
/// Info about a single organ part from organs.csv.
/// </summary>
public record OrganPartInfo(char IdChar, string OrganPartName, string OrganName, string BodyPartName);

/// <summary>
/// Bounding box for a body part region in art coordinates.
/// </summary>
public record ArtBounds(int MinX, int MinY, int MaxX, int MaxY);

/// <summary>
/// Loads and holds all data from a body art folder (ascii_art.txt, layer_map.txt,
/// layer_colors.csv, organs.txt, organs.csv, visual_zones.txt, visual_zones.csv).
/// Provides spatial queries: which organ/body-part is at a given cell, bounding boxes, etc.
/// </summary>
public class BodyArtData
{
    // Grid dimensions
    public int Width { get; private set; }
    public int Height { get; private set; }

    // Parallel grids (all same dimensions)
    public char[,] ArtGrid { get; private set; } = null!;       // Visual glyphs
    public int[,] LayerGrid { get; private set; } = null!;      // Brightness layer index (-1 = none)
    public char[,] OrganGrid { get; private set; } = null!;     // Organ-part id char ('░' = empty)
    public int[,] PartsGrid { get; private set; } = null!;      // Body-part index (-1 = empty)

    // Lookup tables
    public Dictionary<int, Vector4> LayerColors { get; private set; } = null!;
    public Dictionary<char, OrganPartInfo> OrganPartInfos { get; private set; } = null!;
    public Dictionary<int, string> PartIndexToName { get; private set; } = null!;
    public Dictionary<char, List<(int x, int y)>> WoundPositions { get; private set; } = new();

    // Mapping from visual zone names (zone_*) to canonical BodyPart.Id values.
    // Populated on Load from the anatomy factory; not a static field so each anatomy
    // can use a different zone layout.
    private Dictionary<string, string> _zoneToBodyPartId = new();

    // Cached spatial data
    private Dictionary<string, ArtBounds>? _bodyPartBoundsCache;
    private Dictionary<string, ArtBounds>? _rawPartBoundsCache;
    private Dictionary<char, List<(int x, int y)>>? _organPartCellsCache;

    /// <summary>
    /// Load all data from the given folder.
    /// </summary>
    /// <param name="folderPath">Path to the body art folder.</param>
    /// <param name="zoneToBodyPartId">
    /// Optional zone-name → body-part-id mapping for this anatomy.
    /// When null the human default mapping is used for backward compatibility.
    /// </param>
    public static BodyArtData Load(string folderPath, Dictionary<string, string>? zoneToBodyPartId = null)
    {
        folderPath = AssetFolder.Resolve(folderPath);
        var data = new BodyArtData();
        data._zoneToBodyPartId = zoneToBodyPartId ?? Cathedral.Game.Narrative.HumanAnatomyFactory.Instance.GetZoneToBodyPartMapping();

        string organsMapPath = Path.Combine(folderPath, "organs.txt");
        string organsCsvPath = Path.Combine(folderPath, "organs.csv");
        string partsMapPath = Path.Combine(folderPath, "visual_zones.txt");
        string partsCsvPath = Path.Combine(folderPath, "visual_zones.csv");

        var art = LayeredArt.Load(folderPath);
        data.Width       = art.Width;
        data.Height      = art.Height;
        data.ArtGrid     = art.ArtGrid;
        data.LayerGrid   = art.LayerGrid;
        data.LayerColors = art.LayerColors;

        // Load organs.csv → id char to OrganPartInfo
        data.OrganPartInfos = new Dictionary<char, OrganPartInfo>();
        var organCsvLines = File.ReadAllLines(organsCsvPath);
        for (int i = 1; i < organCsvLines.Length; i++)
        {
            var parts = ParseCsvLine(organCsvLines[i]);
            if (parts.Count >= 4)
            {
                char idChar = parts[0].Length > 0 ? parts[0][0] : '?';
                data.OrganPartInfos[idChar] = new OrganPartInfo(idChar, parts[1], parts[2], parts[3]);
            }
        }

        // Load organs.txt grid
        var organLines = File.ReadAllLines(organsMapPath);
        data.OrganGrid = new char[data.Width, data.Height];
        for (int y = 0; y < data.Height; y++)
        {
            string line = y < organLines.Length ? organLines[y] : "";
            for (int x = 0; x < data.Width; x++)
                data.OrganGrid[x, y] = x < line.Length ? line[x] : '░';
        }

        // Load parts.csv → part index to name
        data.PartIndexToName = new Dictionary<int, string>();
        var partCsvLines = File.ReadAllLines(partsCsvPath);
        foreach (var line in partCsvLines)
        {
            var parts = ParseCsvLine(line);
            if (parts.Count >= 2 && int.TryParse(parts[1], out int idx))
                data.PartIndexToName[idx] = parts[0];
        }

        // Load parts.txt grid
        var partLines = File.ReadAllLines(partsMapPath);
        data.PartsGrid = new int[data.Width, data.Height];
        for (int y = 0; y < data.Height; y++)
        {
            string line = y < partLines.Length ? partLines[y] : "";
            for (int x = 0; x < data.Width; x++)
            {
                int partIndex = -1;
                if (x < line.Length)
                {
                    char c = line[x];
                    if (c >= '0' && c <= '9') partIndex = c - '0';
                }
                data.PartsGrid[x, y] = partIndex;
            }
        }

        Console.WriteLine($"BodyArtData: Loaded {data.Width}x{data.Height} art, {data.LayerColors.Count} layers, {data.OrganPartInfos.Count} organ parts");

        // Load wound glyph positions from wounds.txt (optional — silently skip if absent)
        data.WoundPositions = Cathedral.Game.Narrative.WoundRegistry.LoadWoundPositions(folderPath);

        return data;
    }

    /// <summary>
    /// Get the organ part id character at art coordinates, or null if empty/out-of-bounds.
    /// </summary>
    public char? GetOrganPartCharAt(int x, int y)
    {
        if (x < 0 || x >= Width || y < 0 || y >= Height) return null;
        char c = OrganGrid[x, y];
        if (c == '░' || c == ' ') return null;
        // Only return if it's a known organ part id
        return OrganPartInfos.ContainsKey(c) ? c : null;
    }

    /// <summary>
    /// Get the OrganPartInfo at art coordinates, or null if not an organ part.
    /// </summary>
    public OrganPartInfo? GetOrganPartInfoAt(int x, int y)
    {
        var c = GetOrganPartCharAt(x, y);
        if (c == null) return null;
        return OrganPartInfos.TryGetValue(c.Value, out var info) ? info : null;
    }

    /// <summary>
    /// Get the body part id at art coordinates (mapped from 7 parts to 5 body parts).
    /// Returns null if empty/out-of-bounds.
    /// </summary>
    public string? GetBodyPartIdAt(int x, int y)
    {
        if (x < 0 || x >= Width || y < 0 || y >= Height) return null;
        int partIndex = PartsGrid[x, y];
        if (partIndex < 0) return null;
        if (!PartIndexToName.TryGetValue(partIndex, out var partName)) return null;
        return _zoneToBodyPartId.TryGetValue(partName, out var bodyPartId) ? bodyPartId : null;
    }

    /// <summary>
    /// Get the raw part name (7-value) at art coordinates.
    /// </summary>
    public string? GetPartNameAt(int x, int y)
    {
        if (x < 0 || x >= Width || y < 0 || y >= Height) return null;
        int partIndex = PartsGrid[x, y];
        if (partIndex < 0) return null;
        return PartIndexToName.TryGetValue(partIndex, out var name) ? name : null;
    }

    /// <summary>
    /// Get the bounding box of all cells belonging to a body part id (5-value system).
    /// </summary>
    public ArtBounds? GetBodyPartBounds(string bodyPartId)
    {
        _bodyPartBoundsCache ??= BoundsBy(GetBodyPartIdAt);
        return _bodyPartBoundsCache.TryGetValue(bodyPartId, out var bounds) ? bounds : null;
    }

    /// <summary>
    /// Get the bounding box of all cells belonging to a visual zone name (zone_* prefix:
    /// zone_encephalon, zone_visage, zone_trunk, zone_left_arm, zone_right_arm, zone_left_leg, zone_right_leg).
    /// Useful for drawing per-side boxes for limbs.
    /// </summary>
    public ArtBounds? GetRawPartBounds(string rawPartName)
    {
        _rawPartBoundsCache ??= BoundsBy(GetPartNameAt);
        return _rawPartBoundsCache.TryGetValue(rawPartName, out var bounds) ? bounds : null;
    }

    /// <summary>
    /// Get all cell positions for a specific organ part id character.
    /// </summary>
    public List<(int x, int y)> GetOrganPartCells(char organPartIdChar)
    {
        EnsureCellsCache();
        return _organPartCellsCache!.TryGetValue(organPartIdChar, out var cells) ? cells : new List<(int, int)>();
    }

    /// <summary>
    /// Returns the visual-zone raw-part name that contains the first cell of
    /// <paramref name="organPartIdChar"/>. Used to resolve the correct per-limb zone
    /// for anatomies (e.g. beast) that are not in the static <c>LimbSideToRawPart</c> map.
    /// </summary>
    public string? GetRawPartNameForOrganPartChar(char organPartIdChar)
    {
        var cells = GetOrganPartCells(organPartIdChar);
        if (cells.Count == 0) return null;
        return GetPartNameAt(cells[0].x, cells[0].y);
    }

    /// <summary>
    /// Get the layer color for a cell at art coordinates.
    /// </summary>
    public Vector4 GetLayerColorAt(int x, int y)
    {
        if (x < 0 || x >= Width || y < 0 || y >= Height) return Config.Colors.Black;
        int layerIndex = LayerGrid[x, y];
        return LayerColors.TryGetValue(layerIndex, out var c) ? c : Config.Colors.Black;
    }

    /// <summary>
    /// Check if a cell is part of the body (non-background).
    /// </summary>
    public bool IsBodyCell(int x, int y)
    {
        if (x < 0 || x >= Width || y < 0 || y >= Height) return false;
        return PartsGrid[x, y] >= 0;
    }

    // ── Private helpers ──────────────────────────────────────

    /// <summary>The box round every cell <paramref name="nameOf"/> gives the same name to.</summary>
    private Dictionary<string, ArtBounds> BoundsBy(Func<int, int, string?> nameOf)
    {
        var bounds = new Dictionary<string, ArtBounds>();
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                if (nameOf(x, y) is not { } name) continue;
                bounds[name] = bounds.TryGetValue(name, out var b)
                    ? new ArtBounds(Math.Min(b.MinX, x), Math.Min(b.MinY, y), Math.Max(b.MaxX, x), Math.Max(b.MaxY, y))
                    : new ArtBounds(x, y, x, y);
            }
        return bounds;
    }

    private void EnsureCellsCache()
    {
        if (_organPartCellsCache != null) return;
        _organPartCellsCache = new Dictionary<char, List<(int x, int y)>>();

        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                var c = GetOrganPartCharAt(x, y);
                if (c == null) continue;

                if (!_organPartCellsCache.ContainsKey(c.Value))
                    _organPartCellsCache[c.Value] = new List<(int, int)>();
                _organPartCellsCache[c.Value].Add((x, y));
            }
        }
    }

    private static List<string> ParseCsvLine(string line)
    {
        var fields = new List<string>();
        var current = new StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (c == '"') inQuotes = !inQuotes;
            else if (c == ',' && !inQuotes) { fields.Add(current.ToString()); current.Clear(); }
            else current.Append(c);
        }
        fields.Add(current.ToString());
        return fields;
    }
}
