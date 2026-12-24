using System;
using System.Linq;
using Cathedral.Game.History;
using Cathedral.Game.Narrative.Fit;
using Cathedral.Game.Narrative.Memory;

namespace Cathedral.Game.Narrative.ModiMentis;

/// <summary>
/// The iconography of one subject of history: a mind made of one image of it, learnt by examining a
/// piece of art that shows it (<c>ArtPiecePointOfInterest</c>). A template filled from its subject,
/// the depiction it was learnt from and, where the book that made the subject known there told it
/// otherwise, that book's version — as the childhood memory is filled from a childhood.
///
/// <para><b>Its id is all of that</b>: <c>iconography:&lt;subject&gt;#&lt;depiction&gt;</c>, and
/// <c>@&lt;book&gt;.&lt;reference&gt;</c> where a distortion colours it. The keys are positions in the
/// world's lists (<see cref="Iconography"/>), the same in every regeneration of the same world, so a
/// save that holds only the id rebuilds the same mind. It is read against the published world
/// (<see cref="WorldSites.History"/>) on first use, since a save is rebuilt before its world is
/// regenerated; <c>TryContinueSavedRun</c> then refuses a save whose minds do not resolve
/// (<see cref="Resolves"/>). Two minds of one subject are one mind to a body: learning the same
/// subject from another image trains the one already held (<see cref="SameSubject"/>).</para>
///
/// <para>It has no parameterless constructor, so the registry never treats it as a template or hands it
/// to NPCs through the ordinary pools; they are given one by <c>NpcContentGenerator</c>.</para>
/// </summary>
public sealed class IconographyModusMentis : ModusMentis, IHasOwnAspects
{
    public const string Prefix = "iconography:";

    private readonly string _id;
    private readonly object _gate = new();
    private bool _resolved;
    private object? _subject;
    private Depiction? _depiction;
    private Distortion? _distortion;
    private HistoricEvent? _through;

    /// <summary>A mind from its id, resolved against the published world on first use.</summary>
    public IconographyModusMentis(string id) => _id = id;

    /// <summary>A mind of <paramref name="subject"/> as <paramref name="depiction"/> shows it, on <paramref name="world"/>.</summary>
    public static IconographyModusMentis Of(WorldHistory world, KnownSubject subject, Depiction depiction)
    {
        var all = Iconography.Of(subject.Subject, world).ToList();
        int index = Math.Max(0, all.IndexOf(depiction));
        string id = $"{Prefix}{subject.Key}#{index}";
        if (subject.Distortion != null && subject.Through != null
            && BookKey(subject.Book, world) is { } book
            && subject.Book.References.FindIndex(r => r.Event == subject.Through && r.Distortion == subject.Distortion) is int r and >= 0)
            id += $"@{book}.{r}";
        var mind = new IconographyModusMentis(id);
        mind.Fill(subject.Subject, all[index], subject.Distortion, subject.Through);
        return mind;
    }

    /// <summary>The key of a book: its place in the world's own books, or in the empire's library.</summary>
    public static string? BookKey(Book book, WorldHistory world)
    {
        int i = world.Books.IndexOf(book);
        if (i >= 0) return $"w.b{i}";
        i = world.Empire.Books.IndexOf(book);
        return i >= 0 ? $"e.b{i}" : null;
    }

    private void Fill(object subject, Depiction depiction, Distortion? distortion, HistoricEvent? through)
    {
        _subject = subject;
        _depiction = depiction;
        _distortion = distortion;
        _through = through;
        _resolved = true;
    }

    /// <summary>Reads the id against <paramref name="world"/>. False when it names nothing there.</summary>
    private bool TryResolve(WorldHistory? world)
    {
        lock (_gate)
        {
            if (_resolved) return _subject != null;
            if (world == null) return false;
            _resolved = true;
            var body = _id[Prefix.Length..];
            string? bookPart = null;
            int at = body.IndexOf('@');
            if (at >= 0) { bookPart = body[(at + 1)..]; body = body[..at]; }
            int hash = body.IndexOf('#');
            if (hash < 0 || !int.TryParse(body[(hash + 1)..], out int index)) return false;
            var subject = Iconography.Resolve(body[..hash], world);
            if (subject == null) return false;
            var all = Iconography.Of(subject, world);
            if (index < 0 || index >= all.Count) return false;
            Distortion? distortion = null;
            HistoricEvent? through = null;
            if (bookPart != null)
            {
                int dot = bookPart.LastIndexOf('.');
                if (dot < 0 || !int.TryParse(bookPart[(dot + 1)..], out int r)) return false;
                var key = bookPart[..dot];
                var books = key.StartsWith("w.b", StringComparison.Ordinal) ? world.Books : world.Empire.Books;
                if (!int.TryParse(key[3..], out int b) || b < 0 || b >= books.Count) return false;
                var refs = books[b].References;
                if (r < 0 || r >= refs.Count) return false;
                distortion = refs[r].Distortion;
                through = refs[r].Event;
            }
            _subject = subject;
            _depiction = all[index];
            _distortion = distortion;
            _through = through;
            return true;
        }
    }

    private bool Ready => TryResolve(WorldSites.History);

    /// <summary>Whether the id names a subject on <paramref name="world"/>: the check a continued save must pass.</summary>
    public bool Resolves(WorldHistory world) => TryResolve(world);

    /// <summary>The key of its subject, the part of the id two images of one subject share.</summary>
    public string SubjectKey
    {
        get
        {
            var body = _id[Prefix.Length..];
            int hash = body.IndexOf('#');
            return hash < 0 ? body : body[..hash];
        }
    }

    public bool SameSubject(ModusMentis other) => other is IconographyModusMentis o && o.SubjectKey == SubjectKey;

    public object? Subject => Ready ? _subject : null;
    public Depiction? Depiction => Ready ? _depiction : null;
    public SubjectKind Kind => Ready && _subject != null ? Iconography.KindOf(_subject) : SubjectKind.Calamity;

    /// <summary>The subject's name ("the Battle of Hollowmere"): what the mind is named for, and what its picture has written on it.</summary>
    public string Title => Ready && _subject != null ? Iconography.TitleOf(_subject) : "something long ago";

    private string Scene => Ready && _depiction != null ? _depiction.Scene : "an image whose subject is lost";

    private string? Version => Ready && _distortion != null && _through != null ? _distortion.Describe(_through) : null;

    public override ModusMentis Fresh() => new IconographyModusMentis(_id);

    public override string ModusMentisId => _id;
    public override string DisplayName  => $"Iconography of {Title}";

    public override string MenuDescription
        => $"Knows {Title} by one of its images: {Scene}."
         + (Version is { } v ? $" Knows it as a book of its country tells it, which {v}." : "")
         + " Reads what the figures hold and how they stand, and what the image was made to make its viewers feel.";

    public override string SkillMeans => $"the knowledge of how {Title} is shown";
    public override ModusMentisFunction[] Functions => new[] { ModusMentisFunction.Observation, ModusMentisFunction.Thinking };
    public override string[] Organs => new[] { "eyes", "anamnesis" };
    public override AnatomyCapability RequiredCapabilities => AnatomyCapability.Abstraction;
    public override ModusMentisMemoryType MemoryType => ModusMentisMemoryType.Semantic;

    public override string PersonaTone      => $"someone who carries an image of {Title} in mind";
    public override string PersonaReminder  => $"keeper of an image of {Title}";
    public override string PersonaReminder2 => "someone who sees an old image in what is in front of them";
    public override string StyleInstruction =>
        "Grave and remembering - read whatever is in front of you against the image you carry, and notice what echoes it.";

    public override string PersonaPrompt
        => $@"You are the inner voice of the ICONOGRAPHY OF {Title.ToUpperInvariant()}: the memory of one image of history, and of everything it shows.

You stood before it long enough to keep it: {Scene}. {(Version is { } v ? $"It told the story its own way, as a book of its country does: it {v}. You hold that version, and you are not sure it is the truth. " : "")}You know who is drawn large and who small, what each figure holds, where the light falls and who is left in the dark, and you read the world through it.

Whatever you look at, you look for that image in it: a gesture, a banner, a ruin, a face. Your speech is grave and remembering: 'as in the picture', 'they drew him larger than he was', 'this is how it was shown'.";

    public AspectProfile OwnAspects => new AspectProfile(new[] { (Aspect.Beauty, 2), (Aspect.Sight, 2), (Aspect.Past, 3) })
        .With(SubjectAspects.Of(Kind));

    private static string Capital(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];
}
