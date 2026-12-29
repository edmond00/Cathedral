using System;
using System.Collections.Generic;
using System.Linq;
using Cathedral.Game.Dialogue.Affinity;
using Cathedral.Game.History;
using Cathedral.Game.Narrative;
using Cathedral.Game.Narrative.ModiMentis;
using Cathedral.Game.Npc;

namespace Cathedral.Game.Dialogue.Tree.Trees;
using static Cathedral.Game.Narrative.Fit.Aspect;

/// <summary>
/// "Ask of history" — bringing an old matter up with somebody, and getting them to say what they
/// hold of it.
///
/// <para><b>One tree for each opinion.</b> The conversation is built for the mind being asked for
/// (<see cref="HistoricalModusMentis"/>): its event is named in the lines, what everybody knows of it
/// is said along the way, and how this person takes it is said once, by the line a won conversation
/// ends on. That line is the lesson: the listener comes away with the same opinion, in the same
/// words. The parameterless tree is a specimen of itself for the audits, about an event of no world.</para>
///
/// <para><b>Nobody is asked about a battle out of nowhere.</b> Four ways in — the age of the place,
/// one's own trouble with the matter, the other's family, their name for remembering — come round to
/// the event in the second reply, except the plain one, which names it at once and is over a reply
/// sooner. Then what everybody knows of it is told, and the last reply is how the opinion itself is
/// asked for: plainly, gently, as a judgement, in mourning, as a joke, by needling, or by waiting.</para>
///
/// <para><b>Two lessons on success</b>: the opinion (<see cref="GrantedModusMentisId"/>), and the
/// manner of asking that got it (the resolution's topic).</para>
/// </summary>
public class AskOfHistoryTree : DialogueTree
{
    public const string Id = "ask_of_history";

    private readonly HistoricalModusMentis? _mind;
    private readonly string _event;
    private readonly string _fact;
    private readonly string _said;

    /// <summary>The specimen the registry and the audits read.</summary>
    public AskOfHistoryTree() : this(null) { }

    /// <summary>The conversation that ends, when it is won, on what <paramref name="mind"/> holds.</summary>
    public AskOfHistoryTree(HistoricalModusMentis? mind)
    {
        _mind = mind;
        var e = mind?.Event;
        _event = mind == null ? "the Battle of the Old Bridge" : mind.Title;
        _fact  = e?.Describe() ?? "Two lords fought there over the crossing, and one of them lost it.";
        _said  = mind == null || e == null || WorldSites.History is not { } world
            ? "It should never have been fought. I hold them both to account for it."
            : HistoricalMinds.SaidOf(e, mind.Stance, world);
        EntryNode = Opening();
    }

    public override string TreeId           => Id;
    public override string DisplayName      => "Ask Of History";
    public override string Description      => $"asking somebody what they hold of {_event}";
    public override string NpcDescription   => $"being asked what you hold of {_event}";
    public override string AssociatedVerbId => "ask_of_history";

    public override NpcLineNode EntryNode { get; }

    /// <summary>The opinion that was asked for. The specimen teaches none.</summary>
    public override string? GrantedModusMentisId => _mind?.ModusMentisId;

    protected override IEnumerable<string> AdditionalGrantedModusMentisIds(NpcEntity npc, ResolutionNode resolution)
    {
        if (_mannerLessons.TryGetValue(resolution.Topic ?? "", out var id)) yield return id;
    }

    /// <summary>What each way of asking for the opinion teaches.</summary>
    private static readonly Dictionary<string, string> _mannerLessons = new()
    {
        ["plain"]   = "inquiry",
        ["gentle"]  = "empathy",
        ["judge"]   = "disputation",
        ["mourn"]   = "condolence",
        ["jest"]    = "banter",
        ["needle"]  = "interrogation",
        ["wait"]    = "open_mindedness",
    };

    public override IReadOnlyList<Outcome> SuccessOutcomes => new Outcome[] { new AffinityIncrementOutcome(0) };

    /// <summary>Pressed for what they would rather keep, they think a little less of whoever pressed.</summary>
    public override IReadOnlyList<Outcome> FailureOutcomes => new Outcome[] { new AffinityIncrementOutcome(-1) };

    public override bool IsAvailable(NpcEntity npc, string partyMemberId) => !npc.AffinityTable.IsStranger(partyMemberId);

    private static string Cap(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];

    // ── The last reply: how the opinion is asked for ──────────────────────────

    private PlayerOption Plain(string at, int depth) => new PlayerOption($"{at}_plain", "ask what they hold of it themselves",
        "And you? What do you hold of it yourself?",
        "I ask them what they hold of it themselves.",
        End(at, "plain", depth,
            "I hold that it is late, and that I have work to do.",
            "I tell them it is late and I have work to do.")).As((Inquiry, 3), (Candor, 2));

    private PlayerOption Gentle(string at, int depth) => new PlayerOption($"{at}_gentle", "promise them it will go no further",
        "It will go no further than the two of us. I only want to understand.",
        "I tell them it will go no further and that I only want to understand.",
        End(at, "gentle", depth,
            "That is what people say before it goes further.",
            "I tell them that is what people say before it goes further.")).As((Comfort, 3), (Secret, 2));

    private PlayerOption Judge(string at, int depth) => new PlayerOption($"{at}_judge", "ask who was in the right",
        "Somebody must have been right and somebody wrong. How do you judge it?",
        "I say somebody must have been right and somebody wrong, and ask how they judge it.",
        End(at, "judge", depth,
            "I am not a court. Find somebody else to pass sentence.",
            "I tell them I am not a court and to find somebody else.")).As((Rule, 3), (Inquiry, 2));

    private PlayerOption Mourn(string at, int depth) => new PlayerOption($"{at}_mourn", "speak of the people who were in it",
        "There were people in it, and nobody ever speaks of them. Do you think of them?",
        "I say nobody ever speaks of the people who were in it, and ask if they think of them.",
        End(at, "mourn", depth,
            "I have enough dead of my own to think of.",
            "I tell them I have enough dead of my own to think of.")).As((Sorrow, 3), (Folk, 2));

    private PlayerOption Jest(string at, int depth) => new PlayerOption($"{at}_jest", "make light of how it is told",
        "It must be better to hear about than it was to stand in. Do you believe the way they tell it?",
        "I joke that it is better to hear about than to stand in, and ask if they believe how it is told.",
        End(at, "jest", depth,
            "It is nothing to laugh about. Not with me.",
            "I tell them it is nothing to laugh about with me.")).As((Mirth, 3), (Past, 1));

    private PlayerOption Needle(string at, int depth) => new PlayerOption($"{at}_needle", "say you expected more from them",
        "Any child could have told me that much. I expected more from you.",
        "I tell them any child knows that much and that I expected more from them.",
        End(at, "needle", depth,
            "Then go and ask a child.",
            "I tell them to go and ask a child.")).As((Pride, 3), (Threat, 2));

    private PlayerOption Wait(string at, int depth) => new PlayerOption($"{at}_wait", "say nothing more and give them time",
        "Take your time. I am in no hurry.",
        "I tell them to take their time, and wait.",
        End(at, "wait", depth,
            "There is nothing to wait for. That was all of it.",
            "I tell them there is nothing to wait for and that was all of it.")).As((Stillness, 3), (Comfort, 1));

    private ResolutionNode End(string at, string manner, int depth, string failure, string failureIndirect) => new(
        nodeId:                 $"{at}_{manner}_end",
        difficulty:             BranchDifficulty.Easy(depth),
        successReplica:         _said,
        successReplicaIndirect: $"I tell them what I hold of {_event}.",
        failureReplica:         failure,
        failureReplicaIndirect: failureIndirect,
        topic:                  manner);

    // ── What everybody knows of it ────────────────────────────────────────────

    private NpcLineNode Telling(string id, string before, string beforeIndirect, string after, params Func<string, int, PlayerOption>[] ways) => new(
        nodeId:          id,
        replica:         $"{before} {_fact} {after}",
        replicaIndirect: $"{beforeIndirect} I tell them what everybody knows of {_event}.",
        replicaHeard:    $"They tell me what everybody knows of {_event}: {_fact}",
        ways.Select(w => w(id, 3)).ToArray());

    // ── The ways in ───────────────────────────────────────────────────────────

    private NpcLineNode ThePlace() => new(
        nodeId:          "history_place",
        replica:         "It is older than anybody who lives here. People remember some things and keep quiet about others.",
        replicaIndirect: "I say it is older than anybody here, and that people remember some things and keep quiet about others.",
        replicaHeard:    "They say people here remember some things and keep quiet about others.",

        new PlayerOption("place_remember", "ask if the matter is remembered here",
            $"Is {_event} remembered here?",
            $"I ask if {_event} is remembered here.",
            Telling("history_remembered", "Of course it is.", "I say it is remembered.", "Everybody knows that much.", Plain, Mourn, Judge)).As((Past, 3), (Inquiry, 2)),

        new PlayerOption("place_quiet", "ask if that is what they keep quiet about",
            $"And {_event}? Is that something people keep quiet about?",
            $"I ask if {_event} is something people keep quiet about.",
            Telling("history_quiet", "Nobody forbids it.", "I say nobody forbids it.", "People say that, and then they talk about the weather.", Gentle, Needle, Wait)).As((Secret, 3), (Inquiry, 2)));

    private NpcLineNode MyOwnTrouble() => new(
        nodeId:          "history_trouble",
        replica:         $"{Cap(_event)}? {_fact} Why does that trouble you?",
        replicaIndirect: $"I say what everybody knows of {_event} and ask why it troubles them.",
        replicaHeard:    $"They tell me what everybody knows of {_event}, {_fact} They ask why it troubles me.",

        new PlayerOption("trouble_judge", "admit you do not know what to think",
            "I know what happened. I do not know what to think of it. How do you see it?",
            "I admit I do not know what to think of it and ask how they see it.",
            End("trouble", "plain", 2,
                "I cannot do your thinking for you.",
                "I tell them I cannot do their thinking for them.")).As((Candor, 3), (Inquiry, 2)),

        new PlayerOption("trouble_grief", "say that it saddens you",
            "It makes me sad, and I was not even there. Does it do that to you?",
            "I say it makes me sad and ask if it does that to them.",
            End("trouble", "mourn", 2,
                "No. And I would not tell you if it did.",
                "I tell them no, and that I would not say if it did.")).As((Sorrow, 3), (Candor, 1)),

        new PlayerOption("trouble_sides", "say you have only heard one side",
            "I have only ever heard one side of it. I would like to hear yours.",
            "I say I have only heard one side and would like to hear theirs.",
            End("trouble", "judge", 2,
                "I have no side in it. Leave me out of it.",
                "I tell them I have no side in it and to leave me out.")).As((Inquiry, 3), (Rule, 2)),

        new PlayerOption("trouble_story", "say you like an old story",
            "It does not trouble me. I like an old story, and I hear you tell them well.",
            "I say it does not trouble me, that I like an old story and hear they tell them well.",
            End("trouble", "jest", 2,
                "It is not a story. People died of it or lived by it.",
                "I tell them it is not a story.")).As((Charm, 3), (Mirth, 2)));

    private NpcLineNode TheirPeople() => new(
        nodeId:          "history_people",
        replica:         "As far back as anybody counted. We had our share of everything that happened.",
        replicaIndirect: "I say my people have been here as far back as anybody counted and had their share of everything.",
        replicaHeard:    "They say their people have always been here and had their share of everything that happened.",

        new PlayerOption("people_share", "ask if the matter touched them",
            $"Did {_event} touch them?",
            $"I ask if {_event} touched their people.",
            Telling("history_touched", "It touched everybody, sooner or later.", "I say it touched everybody.", "That is the part they tell to strangers.", Plain, Gentle, Mourn)).As((Folk, 3), (Past, 2)),

        new PlayerOption("people_childhood", "ask what they were told as a child",
            $"What did they tell you about {_event} when you were small?",
            $"I ask what they were told about {_event} when they were small.",
            Telling("history_childhood", "What everybody tells children.", "I say it is what everybody tells children.", "I asked questions about it, later.", Wait, Jest, Judge)).As((Comfort, 3), (Home, 2)));

    private NpcLineNode TheirName() => new(
        nodeId:          "history_name",
        replica:         "People say a great many things. What do they think I remember?",
        replicaIndirect: "I ask them what people think I remember.",
        replicaHeard:    "They ask me what people think they remember.",

        new PlayerOption("name_best", "say nobody tells the matter as well",
            $"{Cap(_event)}. They say nobody here knows it better.",
            $"I say people think nobody knows {_event} better.",
            Telling("history_best", "They are kind.", "I say people are kind.", "I do not know that there is more to it.", Plain, Jest, Wait)).As((Charm, 3), (Past, 2)),

        new PlayerOption("name_wager", "wager they have nothing new to tell",
            $"{Cap(_event)}. I will wager you cannot tell me one thing I have not heard.",
            $"I wager they cannot tell me anything new about {_event}.",
            Telling("history_wager", "You will have heard this, then.", "I say they will have heard this.", "Have I lost?", Needle, Judge, Gentle)).As((Play, 3), (Pride, 2)));

    private NpcLineNode Opening() => new(
        nodeId:          "history_opening",
        replica:         "You look as if you want to ask me something.",
        replicaIndirect: "I tell them they look as if they want to ask me something.",
        replicaHeard:    "They say I look as if I want to ask them something.",

        new PlayerOption("open_place", "remark on how old the place is",
            "I was thinking how old this place is. A great deal must have happened around it.",
            "I say the place is old and a great deal must have happened around it.",
            ThePlace()).As((Past, 3), (Sight, 2)),

        new PlayerOption("open_trouble", "say plainly what is on your mind",
            $"{Cap(_event)}. I cannot get it out of my head.",
            $"I tell them I cannot get {_event} out of my head.",
            MyOwnTrouble()).As((Candor, 3), (Past, 1)),

        new PlayerOption("open_people", "ask about their family",
            "Have your people always lived in this country?",
            "I ask if their people have always lived in this country.",
            TheirPeople()).As((Folk, 3), (Inquiry, 2)),

        new PlayerOption("open_name", "say they are known for their memory",
            "I hear you remember what other people have forgotten.",
            "I tell them I hear they remember what others have forgotten.",
            TheirName()).As((Charm, 3), (Pride, 1)));
}
