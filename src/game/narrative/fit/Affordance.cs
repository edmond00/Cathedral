namespace Cathedral.Game.Narrative.Fit;

/// <summary>
/// What a thing held in the hand can physically do — the vocabulary an implement is matched to an
/// act in (<see cref="ToolFit"/>). An item carries a few of these at 1 to 3 (3: it is made to; 2: it
/// does it properly though made for something else; 1: it can be made to, clumsily); a verb that
/// takes an implement names the ones that serve it, at 1 to 3 (3: this is how the act is done).
///
/// <para>Physical means only. Nothing here says what an item is for — that is
/// <c>Item.MadeForVerbIds</c> and a verb's reference tools, both settled before this is read.</para>
/// </summary>
public enum Affordance
{
    /// <summary>A slicing edge: knife, sickle, shears, razor, a sharp flake.</summary>
    Edge,
    /// <summary>A hewing edge with weight behind it: axe, hatchet, cleaver, billhook, adze.</summary>
    Chop,
    /// <summary>A piercing point: spear, awl, spike, fork, needle, arrow.</summary>
    Point,
    /// <summary>A point that breaks hard matter: pick, mattock, chisel, wedge.</summary>
    Pick,
    /// <summary>Weight to strike with: hammer, maul, club, a stone that fills the hand.</summary>
    Mass,
    /// <summary>Something to pry with: crowbar, bar, stout pole, the back of a tool.</summary>
    Lever,
    /// <summary>A blade or bowl that moves loose matter: spade, shovel, scoop, ladle.</summary>
    Scoop,
    /// <summary>A hook that catches and draws: fish hook, gaff, crook, grapnel.</summary>
    Hook,
    /// <summary>Something that ties or holds fast: rope, cord, strap, chain, wire.</summary>
    Bind,
    /// <summary>A mesh or cloth that takes a thing by enclosing it: net, snare, sack thrown over.</summary>
    Net,
    /// <summary>Something that holds what is put in it: pail, basket, sack, pot, pouch.</summary>
    Hold,
    /// <summary>A fine stiff thing that works a small mechanism: lockpick, pin, wire, key blank.</summary>
    Probe,
    /// <summary>Length that reaches where the arm does not: pole, staff, rake, long handle.</summary>
    Reach,
    /// <summary>A help to going up or down: rope, ladder, spikes, a climbing hook.</summary>
    Climb,
    /// <summary>Something that bears a body up on water: plank, bladder, cask, raft.</summary>
    Float,
    /// <summary>Something a creature comes to: bait, feed, a tidbit, a bright thing.</summary>
    Lure,
    /// <summary>Something that hides the hand or the face, or deadens a sound: cloak, hood, rag.</summary>
    Cover,
    /// <summary>Something that sheds light: lantern, candle, torch.</summary>
    Light,
}
