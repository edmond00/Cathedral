using System.Collections.Generic;
using System.Linq;
using Cathedral.Game.Scene.Verbs;
using Cathedral.Game.Scene;

namespace Cathedral.Game.Narrative.Rules;

/// <summary>
/// Why a combination was refused, which decides the neutral sentence the acting modus mentis is
/// given to rewrite. Each refusal is its own piece of news: told only that "it did not work", the
/// rewrite picks whichever explanation flatters the character.
/// </summary>
public enum ToolFailureKind
{
    /// <summary>Not a refusal — the combination was accepted.</summary>
    None,
    /// <summary>What the implement can do does not meet what the act needs (<c>ToolFit</c>: of no use).</summary>
    WrongTool,
    /// <summary>The act admits of no implement at all, and this one carried no exception for it.</summary>
    Senseless,
    /// <summary>The implement is made for other work; this is not what it is for.</summary>
    NotItsPurpose,
    /// <summary>The hands have no craft in them; nothing can be used for anything.</summary>
    NoProficiency,
    /// <summary>The implement would serve, and these hands are not practised enough to make it.</summary>
    BeyondSkill,
    /// <summary>The act is a blow, and the thing held is not a weapon.</summary>
    NotAWeapon,
    /// <summary>The act is a blow, and the weapon is heavier than either arm can bear.</summary>
    TooHeavy,
}

/// <summary>What combining this implement with this act comes to, before what it can do is weighed against the act.</summary>
public enum ToolCombinationGate
{
    /// <summary>The body has no craft in its hands at all. Nothing can be used for anything.</summary>
    NoProficiency,

    /// <summary>The implement is made for this act — the verb's own reference tool, or an authored exception.</summary>
    MadeForIt,

    /// <summary>The implement is made for other work, and this is not among it.</summary>
    NotItsPurpose,

    /// <summary>The act admits of no implement, and this one carries no exception for it.</summary>
    ExcludedVerb,

    /// <summary>The act is struck with a fighting medium, and this implement is no weapon.</summary>
    NotAWeapon,

    /// <summary>The act is struck with a fighting medium, and neither arm can bear this weapon.</summary>
    TooHeavy,

    /// <summary>Nothing settles it here: what the implement can do is weighed against what the act needs (<c>ToolFit</c>).</summary>
    ByFit,
}

/// <summary>
/// The whole of what is decided about a combined implement <b>without an LLM</b>, in one place.
///
/// <para>Every gate but the last ends the matter before anything is scored: whether an axe helps
/// one listen to birdsong is a conclusion the category already carries. The last is the fit
/// (<c>ToolFit</c>), a table lookup; the item critic, a language model, once stood there.</para>
///
/// <para><b>The order is load-bearing.</b> Proficiency is asked first because a body that can use
/// nothing can also not use the thing it was handed, purpose or no — and that one line is the whole
/// of the rule that hands with no craft in them (score 0, or disabled by a High-handicap wound) may
/// use no implement at all, for any verb: <c>ToolUsageProficiencyStat</c> reads
/// <c>DerivedStat.GetValue</c>, which already degrades a wound-disabled organ to its worst value.
/// A verb struck with a fighting medium is asked next, because for such a verb the question is not
/// what the implement was made for but whether it is a weapon. The implement's own purpose follows,
/// and settles the matter both ways — a thing made for one work serves that work without
/// argument and no other work at all — which is why it comes before the verb's category: the
/// exception to an excluded act and the refusal of a specialised implement are one declaration read
/// in its two directions.</para>
/// </summary>
public static class ToolCombinationRules
{
    /// <summary>
    /// Everything decidable before the fit is read. <paramref name="verb"/> may be null when the action
    /// carries no preselected verb, which is treated as an ordinary optional act.
    /// <paramref name="wieldable"/> is whether some hand of the acting body could bear the item
    /// (<see cref="PartyMember.CanWieldInSomeHand"/>); it is read only for a blow, since a weapon
    /// combined from the pack is struck with, not carried.
    /// </summary>
    public static ToolCombinationGate Resolve(Verb? verb, Item item, ToolProficiency proficiency,
                                              bool wieldable = true, VerbAction? view = null)
    {
        if (proficiency == ToolProficiency.None) return ToolCombinationGate.NoProficiency;

        // A blow is struck with a fighting medium, and the set of things one strikes with is closed:
        // a weapon, or the body. So both directions are settled here without reading the fit — a sword
        // is what attacking is done with whatever its MadeForVerbIds say, and no argument about a
        // lantern's heft makes it a weapon. See Verb.UsesFightingMedium.
        // A weapon heavier than either arm can bear is no more use in the blow than in the fight
        // that follows it, which would refuse it the same way (PartyMember.WieldedWeapons).
        if (verb?.UsesFightingMedium == true)
            return item is not Cathedral.Fight.IWeaponItem ? ToolCombinationGate.NotAWeapon
                 : !wieldable                              ? ToolCombinationGate.TooHeavy
                 :                                           ToolCombinationGate.MadeForIt;

        if (IsMadeFor(verb, item, view))         return ToolCombinationGate.MadeForIt;
        if (IsMadeForOtherWork(verb, item))      return ToolCombinationGate.NotItsPurpose;
        if (verb?.ToolUse == ToolUsage.Excluded) return ToolCombinationGate.ExcludedVerb;

        return ToolCombinationGate.ByFit;
    }

    /// <summary>
    /// Whether a carried item may be offered for combination with an action at all: a tool, a weapon,
    /// or anything declaring what it was made for — and never a container holding something, since
    /// combining it would mean putting its contents down. The implements beside a waiting act
    /// are drawn from exactly these.
    /// </summary>
    public static bool IsCombinable(Item item)
        => (item.Category is ItemCategory.Tool or ItemCategory.Weapon || item.MadeForVerbIds.Count > 0
            // A trade's implement is combinable whatever its category: the potter's rib and the
            // candle mould are stock on a shelf until somebody brings them to their station.
            || Cathedral.Game.Narrative.Crafting.CraftingModusMentis.IsCraftTool(item))
           && (item is not IContainer c || c.Contents.Count == 0);

    /// <summary>
    /// Whether this implement is one this act is done with — either named by the verb as a reference
    /// tool, or naming the verb among the acts it was made for. Both are matched by id, never by
    /// display name, which is content and free to change.
    /// </summary>
    public static bool IsMadeFor(Verb? verb, Item item, VerbAction? view = null)
    {
        if (verb == null) return false;

        return verb.ReferenceToolIdsFor(view).Contains(item.ItemId)
            || item.MadeForVerbIds.Contains(verb.VerbId);
    }

    /// <summary>
    /// Whether this implement is a single-purpose thing and <b>this is not its purpose</b>. Reading
    /// lenses cannot break ore out of a seam, and the declaration that says what they are for is the
    /// same declaration that says what they are not.
    ///
    /// <para>Asked only of items that declare a purpose at all; a general implement — a knife, a
    /// rope — declares none and is judged on its merits everywhere. Note it reads the item's own
    /// list and never the verb's <c>ReferenceToolIds</c>: being CUT's reference tool says a knife is
    /// good for cutting, not that it is good for nothing else.</para>
    /// </summary>
    public static bool IsMadeForOtherWork(Verb? verb, Item item)
        => item.MadeForVerbIds.Count > 0
        && (verb == null || !item.MadeForVerbIds.Contains(verb.VerbId));

    /// <summary>
    /// The skill of the hands a thing must find to serve, by how well it suits the work
    /// (<see cref="Fit.ToolFit"/>): a thing apt for it serves any trained hand, a proper one a
    /// practised hand, a makeshift one only a master's. Null for a thing of no use: no hand makes
    /// it serve.
    /// </summary>
    public static ToolProficiency? RequiredFor(Fit.ToolDegree degree) => degree switch
    {
        Fit.ToolDegree.Apt       => ToolProficiency.Low,
        Fit.ToolDegree.Proper    => ToolProficiency.Medium,
        Fit.ToolDegree.Makeshift => ToolProficiency.High,
        _                        => null,
    };
}
