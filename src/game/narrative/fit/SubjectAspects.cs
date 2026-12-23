using Cathedral.Game.History;
using static Cathedral.Game.Narrative.Fit.Aspect;

namespace Cathedral.Game.Narrative.Fit;

/// <summary>
/// A thing or a mind whose fit is its own and not its type's alone: a piece of art is its medium and
/// what it shows, an iconography mind is drawn to images and to what its subject was about. Read
/// ahead of the tables (<see cref="ElementAspects.Of(Scene.Element)"/>, <see cref="MindAffinities.Of(ModusMentis)"/>).
/// </summary>
public interface IHasOwnAspects
{
    AspectProfile OwnAspects { get; }
}

/// <summary>What a subject of history is about, by its kind.</summary>
public static class SubjectAspects
{
    public static (Aspect, int)[] Of(SubjectKind kind) => kind switch
    {
        SubjectKind.Battle      => new[] { (Aspect.War, 3), (Violence, 2), (Past, 2) },
        SubjectKind.War         => new[] { (Aspect.War, 3), (Rule, 1), (Past, 2) },
        SubjectKind.Death       => new[] { (Death, 3), (Sorrow, 2), (Past, 2) },
        SubjectKind.Crowning    => new[] { (Rule, 3), (Noble, 2), (Past, 2) },
        SubjectKind.Birth       => new[] { (Noble, 1), (Home, 1), (Past, 2) },
        SubjectKind.Wedding     => new[] { (Noble, 2), (Charm, 1), (Past, 2) },
        SubjectKind.Founding    => new[] { (Rule, 2), (Architecture, 1), (Past, 2) },
        SubjectKind.Fall        => new[] { (Sorrow, 2), (Rule, 1), (Past, 2) },
        SubjectKind.Conquest    => new[] { (Aspect.War, 2), (Rule, 2), (Past, 2) },
        SubjectKind.Faith       => new[] { (Sacred, 3), (Past, 2) },
        SubjectKind.Persecution => new[] { (Sacred, 2), (Violence, 2), (Secret, 1), (Past, 1) },
        SubjectKind.Voyage      => new[] { (Sea, 3), (Trade, 1), (Past, 2) },
        SubjectKind.Ruin        => new[] { (Architecture, 2), (Sorrow, 2), (Past, 3) },
        SubjectKind.Calamity    => new[] { (Past, 3), (Sorrow, 1), (Danger, 1) },
        SubjectKind.Person      => new[] { (Noble, 1), (Pride, 1), (Past, 2) },
        SubjectKind.Realm       => new[] { (Rule, 3), (Past, 2) },
        SubjectKind.Order       => new[] { (Rule, 1), (Secret, 1), (Past, 2) },
        _                       => new[] { (Architecture, 2), (Past, 2) },
    };
}
