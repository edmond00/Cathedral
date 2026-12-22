using Cathedral.Game.Dialogue.Tree;
using Cathedral.Game.Narrative;
using Cathedral.Game.Npc;

namespace Cathedral.Game.Scene.Verbs;

/// <summary>
/// Base for the verbs that trigger a dialogue tree (meet, talk, propose-to-buy/sell, request-job, …).
/// Concrete verbs keep their own <c>IsPossible</c> / <c>Verbatim</c> / <c>SuccessReports</c> and start
/// from <see cref="Listener"/>, the condition they all share.
/// </summary>
public abstract class DialogueVerb : Verb
{
    /// <summary>
    /// The person behind <paramref name="target"/> if they can be spoken to here and now — alive, able
    /// to speak, awake (a sleeper is woken first) and present — or null.
    /// </summary>
    protected static NpcEntity? Listener(Scene scene, PoV pov, Element target)
        => target is SceneNpc { Entity: NpcEntity { IsAlive: true, CanSpeak: true } npc } sceneNpc
           && !SleeperGate.IsAsleep(scene, pov, target)
           && scene.GetNpcsAt(pov.Where, pov.When).Exists(n => n.Id == sceneNpc.Id)
            ? npc : null;

    /// <summary>
    /// Every dialogue verb needs language, so the whole family is declared here once rather than on
    /// each of the twelve. A beast has voice but not speech: it can howl, snarl and be understood as
    /// an animal is understood, and it can never open a tree.
    /// </summary>
    public override AnatomyCapability RequiredCapabilities => AnatomyCapability.Speech;

    /// <summary>
    /// A conversation with the people of a place is the protagonist's to hold. Its replies are
    /// theirs, and what it settles — a trade, a hire, an introduction, a quarrel — is settled with
    /// them. A companion played somewhere else in the place looks, thinks and acts, and does not
    /// speak for the party; among themselves the members speak through the map (Speak).
    /// </summary>
    protected override bool MayBePerformedBy(PartyMember actor) => actor is Protagonist;

    /// <summary>
    /// No implement bears on speech, so the whole family is excluded here rather than twelve times
    /// over. The roll only <i>opens</i> the conversation — everything that follows is the tree's, and
    /// a tree cannot see what was in the speaker's hand. Lending dice to "may I be presented to your
    /// master" for holding an axe is the clearest nonsense the combination could produce.
    /// </summary>
    public override ToolUsage ToolUse => ToolUsage.Excluded;

    /// <summary>
    /// Approaching someone and opening your mouth is the same skill whatever you then say, so every
    /// dialogue verb teaches social interaction. What the <i>conversation</i> teaches is the tree's
    /// business — see <see cref="DialogueTree.GrantedModusMentisId"/>, applied at the resolution.
    /// </summary>
    public override string? GrantedModusMentisId(Element? target) => "social_interaction";
}
