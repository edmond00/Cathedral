namespace Cathedral.Game.Narrative;

/// <summary>
/// How willingly an action modus mentis takes an act on, strongest assent first. Read off the fit
/// between the mind and the act (<c>Fit.WillingnessOf</c>) and narrowed by the rules of choice:
/// eager makes the act one step easier, reluctant one step harder, unwilling is a refusal.
/// </summary>
public enum Willingness { Eager, Willing, Reluctant, Unwilling }
