#nullable disable
namespace Cathedral.Game.AreaArt;

/// <summary>
/// The four lights a picture is drawn in. The game's six periods fold onto them
/// (<c>AreaPictures.TodOf</c>): morning, noon and afternoon are all day.
/// </summary>
public enum Tod { Dawn, Day, Dusk, Night }

/// <summary>
/// The light of an hour, as every generator reads it: how bright the scene is, and how far the
/// hour pulls it towards gold (dawn, day) or purple (dusk, night). One set of numbers for every
/// kind of place is what makes a dusk in a forest and a dusk in a tannery the same dusk.
/// </summary>
public readonly struct Light
{
    /// <summary>Overall brightness of what the hour lights, 0..1.</summary>
    public readonly float K;
    /// <summary>The yellow and purple the hour lays over everything.</summary>
    public readonly float Y, P;
    /// <summary>Brightness of an interior's ambient light from its openings.</summary>
    public readonly float Indoor;
    public readonly Tod Tod;

    public Light(Tod tod)
    {
        Tod = tod;
        (K, Y, P, Indoor) = tod switch
        {
            Tod.Day => (1f, 0.18f, 0f, 0.42f),
            Tod.Dawn => (0.85f, 0.55f, 0.2f, 0.3f),
            Tod.Dusk => (0.72f, 0.35f, 0.5f, 0.2f),
            _ => (0.42f, 0f, 0.7f, 0.1f),
        };
    }

    public bool Dark => Tod is Tod.Night;
    public bool Low => Tod is Tod.Dawn or Tod.Dusk;
    /// <summary>A tint of its own (y, p), pulled towards the hour's.</summary>
    public (float y, float p) Tint(float y, float p) => (MathF.Max(y * (Dark ? 0.4f : 1f), Y * 0.6f), MathF.Max(p, P));
}

/// <summary>
/// What grows over the country a place stands in, which its area kind alone does not say: a pond,
/// a stream or a slope is the same kind of area in a plain and in a forest, and a riverbank the same
/// on a steppe and in a jungle. Declared by the location's scene factory (by its type, never by a
/// name) and handed to the picture with the seed. Only outdoor pictures (<see cref="LandArt"/>) read
/// it: where it is not <see cref="Open"/> and the picture is not already a view among trees, the
/// horizon is closed by a wall of crowns and trees stand at the sides of the view
/// (<see cref="Land.CoverFrame"/>).
/// </summary>
public enum Cover { Open, Wooded, Jungle }

/// <summary>
/// The base of every area picture. A generator paints a <see cref="Canvas"/> — luminance, a yellow
/// and a purple tint, a material — and never chooses a character; the shared
/// <see cref="Converter"/> turns the paint into glyphs, levels it, sharpens it and runs the grit
/// over it. That shared second half, the three-hue <see cref="Palette"/>, the one sky
/// (<see cref="Sky"/>) and the one light per hour (<see cref="Light"/>) are the visual identity: a
/// generator decides only what stands in the place.
///
/// <para><b>One seed is one place.</b> Every shape comes from the seed alone and the hour only
/// relights it: anything drawn at some hours only (stars, a lit window, fireflies) takes a stream of
/// its own (<see cref="Canvas.Sub"/>), so the layout stream is consumed the same way at every
/// hour. Never a <c>System.Random</c>: the canvas's generators are the only ones.</para>
///
/// <para>See the <c>area-art</c> skill for how to write one.</para>
/// </summary>
public abstract class AreaArtGenerator
{
    /// <summary>What the picture is of, for the gallery and the logs: the class name less "Art".</summary>
    public virtual string Name => GetType().Name.EndsWith("Art") ? GetType().Name[..^3] : GetType().Name;

    /// <summary>Whether the picture may be drawn mirrored (decided by the seed). A scene with
    /// writing or a handed layout says no.</summary>
    protected virtual bool Mirrorable => true;

    /// <summary>The grit run over the finished glyphs. Override to calm or roughen a scene.</summary>
    protected virtual Converter.Grit Grit() => new();

    /// <summary>
    /// Paint the place into <paramref name="c"/> in the light of <paramref name="tod"/>. Returns a
    /// short caption of what was drawn ("wheat, a knot of suns"), for the gallery.
    /// </summary>
    protected abstract string Draw(Canvas c, Tod tod);

    /// <summary>
    /// The whole picture: paint, convert, and perhaps mirror. <paramref name="around"/> is where the
    /// place stands, read by the generator through <see cref="Canvas.Around"/>; null draws it out of
    /// any location. <paramref name="cover"/> is what grows over the country (<see cref="Canvas.Cover"/>).
    /// </summary>
    public Art Generate(uint seed, int w, int h, Tod tod, Surround around = null, Cover cover = Cover.Open)
    {
        var c = new Canvas(w, h, seed) { Around = around ?? Surround.None, Cover = cover };
        string caption = Draw(c, tod);
        var art = Converter.Convert(c, Grit(), caption ?? "");
        if (Mirrorable && c.Sub("mirror").Chance(0.5f)) Converter.Mirror(art);
        return art;
    }
}
