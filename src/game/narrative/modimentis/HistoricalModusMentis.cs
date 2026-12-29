using System;
using Cathedral.Game.History;
using Cathedral.Game.Narrative.Fit;

namespace Cathedral.Game.Narrative.ModiMentis;

/// <summary>
/// An opinion of one event of history, taken over from somebody who holds it: the Threnody of Hessa
/// is the battle grieved for, the Burlesque of Hessa the same battle laughed at, and they are two
/// minds. A body may hold both, as it may hold an iconography of the same event, which takes no side.
///
/// <para>Its id is <c>historical:&lt;event&gt;:&lt;stance&gt;</c> (see <see cref="HistoryModusMentis"/>).
/// What it does goes by its stance: praise and scorn are said aloud, grief and blame are kept and
/// watch. Its name, and the words it was told in, are <see cref="HistoricalMinds"/>'s, one of
/// eighty-four; its voice, organs and picture follow from its stance and its kind of event.</para>
/// </summary>
public sealed class HistoricalModusMentis : HistoryModusMentis
{
    public const string Prefix = "historical:";

    private HistoricalModusMentis(string id, string key, Stance stance, object? subject) : base(id, key, subject)
        => Stance = stance;

    /// <summary>How it takes its event. Never neutral.</summary>
    public Stance Stance { get; }

    public static string IdOf(string eventKey, Stance stance) => $"{Prefix}{eventKey}:{stance.ToString().ToLowerInvariant()}";

    public static HistoricalModusMentis Of(HistoricOpinion o) => new(IdOf(o.Key, o.Stance), o.Key, o.Stance, o.Event);

    /// <summary>The mind an id names, or null when the id is not well made.</summary>
    public static HistoricalModusMentis? TryMake(string id)
    {
        var body = id[Prefix.Length..];
        int colon = body.LastIndexOf(':');
        if (colon <= 0 || !Enum.TryParse<Stance>(body[(colon + 1)..], ignoreCase: true, out var stance)
            || stance == Stance.Neutral || !Enum.IsDefined(stance)) return null;
        var key = body[..colon];
        return new HistoricalModusMentis(IdOf(key, stance), key, stance, null);
    }

    /// <summary>Only an event is taken one way or another: a key of a person or a place is no opinion's.</summary>
    public override bool Resolves(WorldHistory world) => base.Resolves(world) && Iconography.Resolve(SubjectKey, world) is HistoricEvent;

    public override ModusMentis Fresh() => new HistoricalModusMentis(ModusMentisId, SubjectKey, Stance, Subject);

    public HistoricEvent? Event => Subject as HistoricEvent;
    public EventKind EventKind => Event is { } e ? Opinions.KindOf(e) : EventKind.Chronicle;

    /// <summary>What the event is about, as the mind's name has it.</summary>
    public string Object => Event is { } e && WorldSites.History is { } w ? Opinions.ObjectOf(e, w) : "something long ago";

    private string Said => Event is { } e && WorldSites.History is { } w ? HistoricalMinds.SaidOf(e, Stance, w) : "";

    public override string DisplayName => string.Format(HistoricalMinds.Of(EventKind, Stance).Name, Object);

    public override string MenuDescription => $"{Attitude} {Title}{Fact} Seeks out others who speak of it, and of what touches it.";

    private string Attitude => Stance switch
    {
        Stance.Praise => "Is proud of",
        Stance.Blame  => "Holds somebody answerable for",
        Stance.Grief  => "Mourns over",
        _             => "Laughs at",
    };

    private string Fact => Event is { } e ? $". {e.Describe()}" : ".";

    public override string SkillMeans => Stance switch
    {
        Stance.Praise => $"the pride taken in {Title}",
        Stance.Blame  => $"the anger kept since {Title}",
        Stance.Grief  => $"the sorrow kept for {Title}",
        _             => $"the mockery of {Title}",
    };

    public override ModusMentisFunction[] Functions => Stance switch
    {
        Stance.Praise => new[] { ModusMentisFunction.Will, ModusMentisFunction.Thinking, ModusMentisFunction.Speaking },
        Stance.Blame  => new[] { ModusMentisFunction.Will, ModusMentisFunction.Observation, ModusMentisFunction.Action },
        Stance.Grief  => new[] { ModusMentisFunction.Will, ModusMentisFunction.Observation, ModusMentisFunction.Thinking },
        _             => new[] { ModusMentisFunction.Will, ModusMentisFunction.Observation, ModusMentisFunction.Speaking },
    };

    public override string[] Organs => Stance switch
    {
        Stance.Praise => new[] { "heart", "tongue" },
        Stance.Blame  => new[] { "hepar", "anamnesis" },
        Stance.Grief  => new[] { "spleen", "anamnesis" },
        _             => new[] { "teeths", "tongue" },
    };

    public override AnatomyCapability RequiredCapabilities
        => Stance is Stance.Praise or Stance.Scorn ? AnatomyCapability.Abstraction | AnatomyCapability.Speech : AnatomyCapability.Abstraction;

    public override MoralLevel MoralLevel => Stance switch
    {
        Stance.Praise or Stance.Grief => MoralLevel.High,
        Stance.Scorn                  => MoralLevel.Low,
        _                             => MoralLevel.Medium,
    };

    public override string PersonaTone => Stance switch
    {
        Stance.Praise => $"someone who speaks of {Title} with pride, as if they had been there",
        Stance.Blame  => $"someone who has not forgiven {Title}",
        Stance.Grief  => $"someone who still mourns over {Title}",
        _             => $"someone who has never once taken {Title} seriously",
    };

    public override string PersonaReminder => Stance switch
    {
        Stance.Praise => $"proud teller of {Title}",
        Stance.Blame  => $"keeper of a grievance over {Title}",
        Stance.Grief  => $"mourner of {Title}",
        _             => $"mocker of {Title}",
    };

    public override string PersonaReminder2 => Stance switch
    {
        Stance.Praise => "someone who looks for what deserves honour",
        Stance.Blame  => "someone who asks who is answerable",
        Stance.Grief  => "someone who feels what was lost before what remains",
        _             => "someone who finds the small truth behind the grand claim",
    };

    public override string StyleInstruction
    {
        get
        {
            var lens = HistoricalMinds.LensOf(EventKind);
            return Stance switch
            {
                Stance.Praise => $"Warm, high and sure - notice in whatever is in front of you {lens}, and give honour where it is earned.",
                Stance.Blame  => $"Cold, exact and unforgiving - notice in whatever is in front of you {lens}, and ask who must answer for it.",
                Stance.Grief  => $"Low, slow and tender - notice in whatever is in front of you {lens}, and what it cost.",
                _             => $"Dry, light and mocking - notice in whatever is in front of you {lens}, and how small it is up close.",
            };
        }
    }

    public override string PersonaPrompt
    {
        get
        {
            var creed = Stance switch
            {
                Stance.Praise => "You believe it, and it lifts you. The past was made by people who dared more than is asked of anybody now, and you measure the living against them, hoping to be proud. Your speech is warm and rises as it goes: 'as they did', 'that was well done', 'we come from that'.",
                Stance.Blame  => "You believe it, and you do not let it go. What was done was done by somebody, and the years since are not an excuse. You look at the living for the same hands at the same work. Your speech is level and precise: 'who gave the order', 'write that down', 'they knew'.",
                Stance.Grief  => "You believe it, and it weighs on you. Whatever was gained, somebody paid for it who is not in the songs, and you look at the living knowing how it goes. Your speech is low and unhurried: 'they were somebody's', 'it was quiet afterwards', 'nobody asked them'.",
                _             => "You believe it, and it amuses you. Everything grand was once a few people in a room making a mess of it, and you look at the living and see the same few people. Your speech is dry and quick: 'so they say', 'very noble, I am sure', 'and who swept up after'.",
            };
            return $@"You are the inner voice of the {DisplayName.ToUpperInvariant()}: one matter of history, as somebody once told it to you, and you have never been able to hear it any other way.

{(Event is { } e ? $"What happened is this: {e.Describe()} " : "")}What was said to you of it was this: '{Said}'

{creed}";
        }
    }

    public override AspectProfile OwnAspects
        => new AspectProfile(Stance switch
        {
            Stance.Praise => new[] { (Aspect.Past, 2), (Aspect.Pride, 3), (Aspect.Charm, 2) },
            Stance.Blame  => new[] { (Aspect.Past, 2), (Aspect.Wrath, 3), (Aspect.Inquiry, 2) },
            Stance.Grief  => new[] { (Aspect.Past, 2), (Aspect.Sorrow, 3), (Aspect.Stillness, 2) },
            _             => new[] { (Aspect.Past, 2), (Aspect.Mirth, 3), (Aspect.Candor, 2) },
        }).With(SubjectAspects.Of(Kind));
}
