using System;
using System.Collections.Generic;
using System.Linq;
using Cathedral.Game.History;
using Cathedral.Game.Narrative;
using Cathedral.Game.Narrative.Fit;

namespace Cathedral.Game.Scene;

// ── Art: what a place has painted, carved, woven or set of what it knows ─────────
//
// Every piece shows one subject of history known where it stands (ArtKnowledge, through the region's
// books), as the book that made it known takes it. Placed by ArtPlacement over a settled scene, never
// by a factory. Examining one teaches the iconography of its subject; contemplating it, the lore of
// its medium.

/// <summary>The twelve media, seven for inside and five for the open air.</summary>
public enum ArtMedium
{
    Fresco, Painting, MarbleSculpture, Tapestry, Print, InkDrawing, StainedGlass,
    BronzeSculpture, StoneSculpture, Mosaic, BasRelief,
    /// <summary>An altar in the open, its front carved with a subject of a faith's history and nothing else.</summary>
    Altar,
}

/// <summary>What each medium is: inside or out, its noun, how a piece of it is spoken of, what it may show.</summary>
public static class ArtMedia
{
    public static readonly IReadOnlyList<ArtMedium> All = Enum.GetValues<ArtMedium>();

    public static bool Outdoor(ArtMedium m) => m is ArtMedium.BronzeSculpture or ArtMedium.StoneSculpture
                                                 or ArtMedium.Mosaic or ArtMedium.BasRelief or ArtMedium.Altar;

    public static bool IsSculpture(ArtMedium m) => m is ArtMedium.MarbleSculpture or ArtMedium.BronzeSculpture
                                                     or ArtMedium.StoneSculpture;

    /// <summary>
    /// The few rules of what a medium may show: a figure in the round shows people, their deaths,
    /// crownings and foundings, a faith or a realm as a figure — never a battle, a war, a conquest, a
    /// calamity, a ruin or a place's view. An altar shows what is of a faith
    /// (<see cref="Iconography.IsOfFaith"/>) and nothing else. Everything else may show anything.
    /// </summary>
    public static bool Shows(ArtMedium m, KnownSubject s)
        => m == ArtMedium.Altar ? Iconography.IsOfFaith(s.Subject) : MayShow(m, s.Kind);

    private static bool MayShow(ArtMedium m, SubjectKind k)
        => !IsSculpture(m) || k is not (SubjectKind.Battle or SubjectKind.War or SubjectKind.Conquest
                                        or SubjectKind.Calamity or SubjectKind.Ruin or SubjectKind.Place);

    public static string Noun(ArtMedium m) => m switch
    {
        ArtMedium.Fresco          => "Fresco",
        ArtMedium.Painting        => "Painting",
        ArtMedium.MarbleSculpture => "Marble",
        ArtMedium.Tapestry        => "Tapestry",
        ArtMedium.Print           => "Print",
        ArtMedium.InkDrawing      => "Ink Drawing",
        ArtMedium.StainedGlass    => "Window",
        ArtMedium.BronzeSculpture => "Bronze",
        ArtMedium.StoneSculpture  => "Statue",
        ArtMedium.Mosaic          => "Mosaic",
        ArtMedium.Altar           => "Altar",
        _                         => "Relief",
    };

    /// <summary>
    /// How the piece stands where it is, as a description opens: a noun phrase, as every point of
    /// interest's description is, since an observation reads it as "This is …" with a mood word in front.
    /// </summary>
    public static string Setting(ArtMedium m, bool grand) => m switch
    {
        ArtMedium.Fresco          => grand ? "A fresco covering the wall from the floor to the vault" : "A fresco painted on the wall",
        ArtMedium.Painting        => grand ? "A great painting in a gilt frame" : "A painting on a wooden panel",
        ArtMedium.MarbleSculpture => grand ? "A marble group on a high plinth" : "A marble figure in a niche",
        ArtMedium.Tapestry        => grand ? "A tapestry hanging the length of the wall" : "A tapestry hanging from a pole",
        ArtMedium.Print           => "A print pinned to the wall, the ink a little smudged",
        ArtMedium.InkDrawing      => "An ink drawing framed under glass",
        ArtMedium.StainedGlass    => grand ? "A tall window of stained glass throwing its colours on the floor" : "A small window of coloured glass set in the wall",
        ArtMedium.BronzeSculpture => grand ? "A bronze group on a pedestal, green with age" : "A bronze figure on a block of stone",
        ArtMedium.StoneSculpture  => grand ? "A stone figure taller than a man, on a base" : "A stone figure at the side",
        ArtMedium.Mosaic          => grand ? "A mosaic of small stones covering the ground and running up the wall" : "A mosaic set into the wall",
        ArtMedium.Altar           => grand ? "A stone altar on three steps, its front carved" : "A small altar in the open air, its front carved",
        _                         => grand ? "A bas-relief running along the face of the wall" : "A bas-relief cut into a block of the wall",
    };

    public static string[] Moods(ArtMedium m) => m switch
    {
        ArtMedium.Fresco          => new[] { "faded", "flaking", "vivid" },
        ArtMedium.Painting        => new[] { "darkened", "varnished", "rich" },
        ArtMedium.MarbleSculpture => new[] { "white", "cold", "polished" },
        ArtMedium.Tapestry        => new[] { "faded", "heavy", "rich" },
        ArtMedium.Print           => new[] { "cheap", "smudged", "plain" },
        ArtMedium.InkDrawing      => new[] { "fine", "spare", "delicate" },
        ArtMedium.StainedGlass    => new[] { "bright", "coloured", "leaded" },
        ArtMedium.BronzeSculpture => new[] { "green", "weathered", "heavy" },
        ArtMedium.StoneSculpture  => new[] { "worn", "grey", "staring" },
        ArtMedium.Mosaic          => new[] { "glittering", "cracked", "bright" },
        ArtMedium.Altar           => new[] { "candled", "worn", "solemn" },
        _                         => new[] { "worn", "carved", "shadowed" },
    };

    /// <summary>The kind of point of interest a piece of this medium is.</summary>
    public static ArtPiecePointOfInterest Make(ArtMedium m, WorldHistory world, KnownSubject subject, Depiction depiction,
                                               bool grand, bool weathered)
    {
        var d = ArtPiecePointOfInterest.Describe(m, world, subject, depiction, grand, weathered);
        string name = $"{Noun(m)} of {subject.Title}";
        var moods = weathered ? Moods(m).Append("broken").ToArray() : Moods(m);
        ArtPiecePointOfInterest piece = m switch
        {
            ArtMedium.Fresco          => new FrescoPointOfInterest(name, d, moods, subject, depiction, weathered),
            ArtMedium.Painting        => new PaintingPointOfInterest(name, d, moods, subject, depiction, weathered),
            ArtMedium.MarbleSculpture => new MarblePointOfInterest(name, d, moods, subject, depiction, weathered),
            ArtMedium.Tapestry        => new TapestryPointOfInterest(name, d, moods, subject, depiction, weathered),
            ArtMedium.Print           => new PrintPointOfInterest(name, d, moods, subject, depiction, weathered),
            ArtMedium.InkDrawing      => new DrawingPointOfInterest(name, d, moods, subject, depiction, weathered),
            ArtMedium.StainedGlass    => new WindowGlassPointOfInterest(name, d, moods, subject, depiction, weathered),
            ArtMedium.BronzeSculpture => new BronzePointOfInterest(name, d, moods, subject, depiction, weathered),
            ArtMedium.StoneSculpture  => new StatuePointOfInterest(name, d, moods, subject, depiction, weathered),
            ArtMedium.Mosaic          => new MosaicPointOfInterest(name, d, moods, subject, depiction, weathered),
            ArtMedium.Altar           => new AltarPointOfInterest(name, d, moods, subject, depiction, weathered),
            _                         => new ReliefPointOfInterest(name, d, moods, subject, depiction, weathered),
        };
        piece.World = world;
        return piece;
    }

    private static string Capital(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];
}

/// <summary>
/// A thing whose name holds proper names ("Bronze of the Death of Daethee"), named in a sentence with
/// its capitals kept. Every other name is lowercased whole there (<see cref="ObservationObject.NeutralPhrase"/>,
/// <c>Verb.DefiniteTarget</c>), which is right for "Beech Tree" and turns "Daethee" into "daethee".
/// </summary>
public interface ITitledElement
{
    /// <summary>"a bronze of the Death of Daethee".</summary>
    string IndefinitePhrase { get; }

    /// <summary>"the bronze of the Death of Daethee".</summary>
    string DefinitePhrase { get; }
}

/// <summary>
/// A piece of art: one subject of history, shown as one of its depictions (the one whose stance is
/// the book's that made it known here), told the book's way where the book distorts it. Its fit is
/// its medium's row and its subject's kind (<see cref="IHasOwnAspects"/>).
/// </summary>
public abstract class ArtPiecePointOfInterest : PointOfInterest, IHasOwnAspects, ITitledElement
{
    protected ArtPiecePointOfInterest(string name, string lemma, List<string> descriptions, string[] moods,
                                      KnownSubject subject, Depiction depiction, bool weathered)
        : base(name, lemma, descriptions, null, moods)
    {
        Subject = subject;
        Depiction = depiction;
        Weathered = weathered;
        Senses = SensoryProfile.Beautiful;
    }

    public abstract ArtMedium Medium { get; }

    /// <summary>What it shows, and through which book it is known here.</summary>
    public KnownSubject Subject { get; }

    /// <summary>The image of its subject it is.</summary>
    public Depiction Depiction { get; }

    /// <summary>What is left of it in a ruin.</summary>
    public bool Weathered { get; }

    /// <summary>
    /// Whether it was contemplated this visit (<see cref="ArtContemplatedOutcome"/>): a lore of its
    /// medium that has had its look goes on to the next piece.
    /// </summary>
    public bool Contemplated { get; internal set; }

    /// <summary>The piece in a sentence: "a bronze of the Death of Daethee", the subject's capitals kept.</summary>
    public string IndefinitePhrase
    {
        get
        {
            var noun = ArtMedia.Noun(Medium).ToLowerInvariant();
            return $"{("aeiou".Contains(noun[0]) ? "an" : "a")} {noun} of {Subject.Title}";
        }
    }

    /// <summary>"the bronze of the Death of Daethee".</summary>
    public string DefinitePhrase => $"the {ArtMedia.Noun(Medium).ToLowerInvariant()} of {Subject.Title}";

    /// <summary>The world whose history it shows.</summary>
    public WorldHistory? World { get; internal set; }

    /// <summary>What examining it teaches: the iconography of its subject, the same whatever side the piece takes.</summary>
    public Narrative.ModiMentis.IconographyModusMentis? Iconography
        => World == null ? null : Narrative.ModiMentis.IconographyModusMentis.Of(Subject);

    /// <summary>What contemplating it teaches: the lore of its medium.</summary>
    public ModusMentis MediumLore => Medium switch
    {
        ArtMedium.Fresco          => Lore<Narrative.ModiMentis.FrescoLoreModusMentis>(),
        ArtMedium.Painting        => Lore<Narrative.ModiMentis.PaintingLoreModusMentis>(),
        ArtMedium.MarbleSculpture => Lore<Narrative.ModiMentis.MarbleLoreModusMentis>(),
        ArtMedium.Tapestry        => Lore<Narrative.ModiMentis.TapestryLoreModusMentis>(),
        ArtMedium.Print           => Lore<Narrative.ModiMentis.PrintLoreModusMentis>(),
        ArtMedium.InkDrawing      => Lore<Narrative.ModiMentis.InkLoreModusMentis>(),
        ArtMedium.StainedGlass    => Lore<Narrative.ModiMentis.StainedGlassLoreModusMentis>(),
        ArtMedium.BronzeSculpture => Lore<Narrative.ModiMentis.BronzeLoreModusMentis>(),
        ArtMedium.StoneSculpture  => Lore<Narrative.ModiMentis.StatuaryLoreModusMentis>(),
        ArtMedium.Mosaic          => Lore<Narrative.ModiMentis.MosaicLoreModusMentis>(),
        ArtMedium.Altar           => Lore<Narrative.ModiMentis.AltarLoreModusMentis>(),
        _                         => Lore<Narrative.ModiMentis.ReliefLoreModusMentis>(),
    };

    private static ModusMentis Lore<T>() where T : ModusMentis, new()
        => ModusMentisRegistry.Instance.GetModusMentis(typeof(T)) ?? new T();

    public AspectProfile OwnAspects
        => (ElementAspects.Kinds.Find(GetType()) ?? AspectProfile.Empty).With(SubjectAspects.Of(Subject.Kind));

    /// <summary>The piece's descriptions: what it shows, the version it tells, what is left of it.</summary>
    internal static List<string> Describe(ArtMedium m, WorldHistory world, KnownSubject s, Depiction d, bool grand, bool weathered)
    {
        // Noun phrases, one picked per observation: each names the piece, so none leaves it unsaid.
        var setting = ArtMedia.Setting(m, grand);
        var list = new List<string> { $"{setting}: {d.Scene}" };
        if (s.Distortion != null && s.Through != null)
            list.Add($"{setting}, showing {s.Title} as a book of the region tells it, the book that {s.Distortion.Describe(s.Through)}");
        if (weathered) list.Add($"{setting}, weathered and broken, much of it lost to the rain and to time");
        return list;
    }
}

public sealed class FrescoPointOfInterest : ArtPiecePointOfInterest
{
    public const string Lemma = "fresco";
    public FrescoPointOfInterest(string n, List<string> d, string[] m, KnownSubject s, Depiction p, bool w) : base(n, Lemma, d, m, s, p, w) { }
    public override ArtMedium Medium => ArtMedium.Fresco;
}

public sealed class PaintingPointOfInterest : ArtPiecePointOfInterest
{
    public const string Lemma = "painting";
    public PaintingPointOfInterest(string n, List<string> d, string[] m, KnownSubject s, Depiction p, bool w) : base(n, Lemma, d, m, s, p, w) { }
    public override ArtMedium Medium => ArtMedium.Painting;
}

/// <summary>A marble sculpture, indoors.</summary>
public sealed class MarblePointOfInterest : ArtPiecePointOfInterest
{
    public const string Lemma = "marble";
    public MarblePointOfInterest(string n, List<string> d, string[] m, KnownSubject s, Depiction p, bool w) : base(n, Lemma, d, m, s, p, w) { }
    public override ArtMedium Medium => ArtMedium.MarbleSculpture;
}

public sealed class TapestryPointOfInterest : ArtPiecePointOfInterest
{
    public const string Lemma = "tapestry";
    public TapestryPointOfInterest(string n, List<string> d, string[] m, KnownSubject s, Depiction p, bool w) : base(n, Lemma, d, m, s, p, w) { }
    public override ArtMedium Medium => ArtMedium.Tapestry;
}

/// <summary>A print, a woodcut or an engraving pulled on paper.</summary>
public sealed class PrintPointOfInterest : ArtPiecePointOfInterest
{
    public const string Lemma = "print";
    public PrintPointOfInterest(string n, List<string> d, string[] m, KnownSubject s, Depiction p, bool w) : base(n, Lemma, d, m, s, p, w) { }
    public override ArtMedium Medium => ArtMedium.Print;
}

/// <summary>An ink drawing.</summary>
public sealed class DrawingPointOfInterest : ArtPiecePointOfInterest
{
    public const string Lemma = "drawing";
    public DrawingPointOfInterest(string n, List<string> d, string[] m, KnownSubject s, Depiction p, bool w) : base(n, Lemma, d, m, s, p, w) { }
    public override ArtMedium Medium => ArtMedium.InkDrawing;
}

/// <summary>A window of stained glass.</summary>
public sealed class WindowGlassPointOfInterest : ArtPiecePointOfInterest
{
    public const string Lemma = "window";
    public WindowGlassPointOfInterest(string n, List<string> d, string[] m, KnownSubject s, Depiction p, bool w) : base(n, Lemma, d, m, s, p, w) { }
    public override ArtMedium Medium => ArtMedium.StainedGlass;
}

/// <summary>A bronze sculpture, in the open air.</summary>
public sealed class BronzePointOfInterest : ArtPiecePointOfInterest
{
    public const string Lemma = "bronze";
    public BronzePointOfInterest(string n, List<string> d, string[] m, KnownSubject s, Depiction p, bool w) : base(n, Lemma, d, m, s, p, w) { }
    public override ArtMedium Medium => ArtMedium.BronzeSculpture;
}

/// <summary>A stone sculpture, in the open air.</summary>
public sealed class StatuePointOfInterest : ArtPiecePointOfInterest
{
    public const string Lemma = "statue";
    public StatuePointOfInterest(string n, List<string> d, string[] m, KnownSubject s, Depiction p, bool w) : base(n, Lemma, d, m, s, p, w) { }
    public override ArtMedium Medium => ArtMedium.StoneSculpture;
}

public sealed class MosaicPointOfInterest : ArtPiecePointOfInterest
{
    public const string Lemma = "mosaic";
    public MosaicPointOfInterest(string n, List<string> d, string[] m, KnownSubject s, Depiction p, bool w) : base(n, Lemma, d, m, s, p, w) { }
    public override ArtMedium Medium => ArtMedium.Mosaic;
}

/// <summary>A bas-relief, cut into a wall or a gate.</summary>
public sealed class ReliefPointOfInterest : ArtPiecePointOfInterest
{
    public const string Lemma = "relief";
    public ReliefPointOfInterest(string n, List<string> d, string[] m, KnownSubject s, Depiction p, bool w) : base(n, Lemma, d, m, s, p, w) { }
    public override ArtMedium Medium => ArtMedium.BasRelief;
}

/// <summary>An altar in the open air, raised to something a faith remembers.</summary>
public sealed class AltarPointOfInterest : ArtPiecePointOfInterest
{
    public const string Lemma = "altar";
    public AltarPointOfInterest(string n, List<string> d, string[] m, KnownSubject s, Depiction p, bool w) : base(n, Lemma, d, m, s, p, w) { }
    public override ArtMedium Medium => ArtMedium.Altar;
}
