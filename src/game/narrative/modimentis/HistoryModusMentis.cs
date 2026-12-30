using System;
using System.Collections.Generic;
using Cathedral.Game.History;
using Cathedral.Game.Narrative.Fit;
using Cathedral.Game.Narrative.Memory;
using Cathedral.Game.Scene.Verbs;

namespace Cathedral.Game.Narrative.ModiMentis;

/// <summary>
/// A mind about one thing that happened, or one person, place, faith or house of the past: an
/// <see cref="IconographyModusMentis"/> (what an image of it shows, neutral, learnt from art) or a
/// <see cref="HistoricalModusMentis"/> (an opinion of it, learnt from people). A template filled from
/// its subject, as the childhood memory is filled from a childhood.
///
/// <para><b>Its id names its subject by key</b> (<see cref="Iconography.KeyOf"/>): a position in the
/// world's lists, the same in every regeneration of the same world, so a save that holds only the id
/// rebuilds the same mind. It is read against the published world (<see cref="WorldSites.History"/>)
/// on first use, since a save is rebuilt before its world is regenerated; <c>TryContinueSavedRun</c>
/// then refuses a save whose minds do not resolve (<see cref="Resolves"/>).</para>
///
/// <para>It has no parameterless constructor, so the registry never treats it as a template or hands
/// it to anybody through the ordinary pools. <see cref="FromId"/> is what makes one from an id, and
/// everything that would look an id up in the registry alone asks it too.</para>
///
/// <para><b>Every one is a will</b>, and wants what hangs together with its subject
/// (<see cref="HistoryGraph"/>): to ask somebody who holds an opinion of a related matter the member
/// does not hold (<see cref="AskOfHistoryVerb"/>, which nothing but such a will can open), and to
/// examine a piece of art showing a related subject whose image they do not know.</para>
/// </summary>
public abstract class HistoryModusMentis : ModusMentis, IHasOwnAspects
{
    private readonly string _id;
    private readonly object _gate = new();
    private object? _subject;
    private bool _looked;

    protected HistoryModusMentis(string id, string subjectKey, object? subject = null)
    {
        _id = id;
        SubjectKey = subjectKey;
        _subject = subject;
        _looked = subject != null;
    }

    /// <summary>The mind an id names, or null when it is no history mind's. Whether its subject exists is <see cref="Resolves"/>.</summary>
    public static HistoryModusMentis? FromId(string id)
    {
        if (id.StartsWith(IconographyModusMentis.Prefix, StringComparison.Ordinal)) return new IconographyModusMentis(id);
        if (id.StartsWith(HistoricalModusMentis.Prefix, StringComparison.Ordinal)) return HistoricalModusMentis.TryMake(id);
        return null;
    }

    /// <summary><see cref="FromId"/>, only when it names something on the world being played.</summary>
    public static HistoryModusMentis? Known(string id)
        => FromId(id) is { } mind && WorldSites.History is { } world && mind.Resolves(world) ? mind : null;

    /// <summary>The key of its subject (<see cref="Iconography.KeyOf"/>).</summary>
    public string SubjectKey { get; }

    /// <summary>Whether the id names a subject on <paramref name="world"/>: the check a continued save must pass.</summary>
    public virtual bool Resolves(WorldHistory world) => Look(world) != null;

    private object? Look(WorldHistory? world)
    {
        lock (_gate)
        {
            if (_looked) return _subject;
            if (world == null) return null;
            _looked = true;
            return _subject = Iconography.Resolve(SubjectKey, world);
        }
    }

    /// <summary>What it is about, or null while no world is published.</summary>
    public object? Subject => Look(WorldSites.History);

    public SubjectKind Kind => Subject is { } s ? Iconography.KindOf(s) : SubjectKind.Calamity;

    /// <summary>The subject's title ("the Battle of Hollowmere").</summary>
    public string Title => Subject is { } s ? Iconography.TitleOf(s) : "something long ago";

    public override string ModusMentisId => _id;

    public override AnatomyCapability RequiredCapabilities => AnatomyCapability.Abstraction;
    public override ModusMentisMemoryType MemoryType => ModusMentisMemoryType.Semantic;

    public override WillTargets? Will => WillTargets.Of(
        WillTarget.To<AskOfHistoryVerb>($"hear what people hold of {Title} and of what touches it")
                  .ForVariant(v => v is HistoricalModusMentis { Event: { } told } && Subject is { } s && HistoryGraph.AreRelated(s, told), $"touching {SubjectKey}"),
        WillTarget.To<ExamineVerb>($"see an image of what touches {Title}")
                  .On<Cathedral.Game.Scene.ArtPiecePointOfInterest>()
                  .Where(e => e is Cathedral.Game.Scene.ArtPiecePointOfInterest art && Subject is { } s
                              && HistoryGraph.AreRelated(s, art.Subject.Subject), $"touching {SubjectKey}")
                  .For((action, actor) => action.Target is Cathedral.Game.Scene.ArtPiecePointOfInterest { Iconography: { } icon }
                                          && icon.HeldIn(actor) == null, "not known yet"));

    public override IReadOnlyList<Type> WillPlaces => Places.Of(Places.Settled, Places.Stronghold, Places.Sacred, Places.Learning);

    public abstract AspectProfile OwnAspects { get; }
}
