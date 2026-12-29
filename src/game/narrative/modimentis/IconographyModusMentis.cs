using Cathedral.Game.History;
using Cathedral.Game.Narrative.Fit;

namespace Cathedral.Game.Narrative.ModiMentis;

/// <summary>
/// The iconography of one subject of history: how it is shown, learnt by examining a piece of art of
/// it (<c>ArtPiecePointOfInterest</c>). One mind a subject, whatever piece it was learnt from and
/// whatever side the piece took: a triumph and a mockery of the same battle hold the same banners.
/// What to think of it is learnt from people (<see cref="HistoricalModusMentis"/>).
///
/// <para>Its id is <c>iconography:&lt;subject&gt;</c>. See <see cref="HistoryModusMentis"/>.</para>
/// </summary>
public sealed class IconographyModusMentis : HistoryModusMentis
{
    public const string Prefix = "iconography:";

    /// <summary>A mind from its id, resolved against the published world on first use.</summary>
    public IconographyModusMentis(string id) : this(id, null) { }

    private IconographyModusMentis(string id, object? subject) : base(id, id[Prefix.Length..], subject) { }

    /// <summary>The iconography of <paramref name="subject"/>.</summary>
    public static IconographyModusMentis Of(KnownSubject subject) => new(Prefix + subject.Key, subject.Subject);

    public override ModusMentis Fresh() => new IconographyModusMentis(ModusMentisId, Subject);

    public override string DisplayName  => $"Iconography of {Title}";

    public override string MenuDescription
        => $"Knows how {Title} is shown: who is drawn large and who small, what each figure holds, and what an image of it was made to make its viewers feel. "
         + "Reads the same signs wherever they return, and seeks out other images and other tellings of what touches it.";

    public override string SkillMeans => $"the knowledge of how {Title} is shown";
    public override ModusMentisFunction[] Functions
        => new[] { ModusMentisFunction.Will, ModusMentisFunction.Observation, ModusMentisFunction.Thinking };
    public override string[] Organs => new[] { "eyes", "anamnesis" };

    public override string PersonaTone      => $"someone who carries an image of {Title} in mind";
    public override string PersonaReminder  => $"keeper of an image of {Title}";
    public override string PersonaReminder2 => "someone who sees an old image in what is in front of them";
    public override string StyleInstruction =>
        "Grave and remembering - read whatever is in front of you against the image you carry, and notice what echoes it.";

    public override string PersonaPrompt
        => $@"You are the inner voice of the ICONOGRAPHY OF {Title.ToUpperInvariant()}: the memory of how one matter of history is shown, in paint and stone and thread.

{(Subject is HistoricEvent e ? $"What it shows is this: {Telling.Of(e)} " : "")}You stood before an image of it long enough to keep it. You know who is drawn large and who small, what each figure holds, where the light falls and who is left in the dark, and you read the world through it. You take no side in it: you know what was shown, and that whoever paid for it chose what to show.

Whatever you look at, you look for that image in it: a gesture, a banner, a ruin, a face. Your speech is grave and remembering: 'as in the picture', 'they drew him larger than he was', 'this is how it was shown'.";

    public override AspectProfile OwnAspects
        => new AspectProfile(new[] { (Aspect.Beauty, 2), (Aspect.Sight, 2), (Aspect.Past, 3) }).With(SubjectAspects.Of(Kind));
}
