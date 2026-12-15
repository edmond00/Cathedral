namespace Cathedral.Game.Narrative.Reminescence;

/// <summary>
/// Static description of a single childhood-reminescence fragment.
/// A fragment is the reminescence equivalent of a point of interest:
/// its <see cref="ObservationText"/> is a vague, impressionistic description the player sees
/// during the observation phase, without revealing what the fragment is.
/// The <see cref="OutcomeText"/> is the concrete memory recovered only after REMEMBER fires —
/// it is shown in the outcome narration block and saved to <see cref="ChildhoodHistory"/>.
/// </summary>
public sealed class FragmentData
{
    /// <summary>The vague name of the fragment ("a laugh", "a small hairpin", ...).</summary>
    public string Name => Economy.CoinWords.Resolve(_name);
    private readonly string _name;

    /// <summary>
    /// Vague, impressionistic one-liner used as the POI description during the observation phase.
    /// Should not reveal who, what or where — only a raw sensory impression.
    /// Example: "a warm, distant laugh dissolving into darkness".
    /// </summary>
    public string ObservationText => Economy.CoinWords.Resolve(_observation);
    private readonly string _observation;

    /// <summary>
    /// Concrete one-liner revealed only after REMEMBER executes.
    /// Used in the outcome narration block and saved to <see cref="ChildhoodHistory"/>.
    /// Example: "you remember the laugh of your father at the stable where you spent your childhood".
    /// </summary>
    public string OutcomeText => Economy.CoinWords.Resolve(_outcome);
    private readonly string _outcome;

    /// <summary>What REMEMBERing this fragment grants and which reminescence to enter next.</summary>
    public FragmentOutcome Outcome { get; }

    /// <summary>Alias for <see cref="OutcomeText"/> — used when saving to childhood history.</summary>
    public string Summary => OutcomeText;

    /// <summary>
    /// Short biographical phrase appended to the location line in history prompts.
    /// E.g. "living by your wits on the street". Empty for fragments that only
    /// establish a location without adding further biographical detail.
    /// </summary>
    public string ContextSummary => Economy.CoinWords.Resolve(_context);
    private readonly string _context;

    public FragmentData(string name, string observationText, string outcomeText, FragmentOutcome outcome,
        string contextSummary = "")
    {
        _name           = name;
        _observation    = observationText;
        _outcome        = outcomeText;
        Outcome         = outcome;
        _context        = contextSummary;
    }
}
