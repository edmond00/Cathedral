using System;
using System.Collections.Generic;
using Cathedral.Game.Narrative;

namespace Cathedral.Game;

/// <summary>
/// The overall debug strategy chosen by the user at the start of an action execution.
/// </summary>
public enum DebugStrategy
{
    /// <summary>A leftover of the item critic, whose plausibility check it failed. Nothing checks plausibility now; the dice are passed.</summary>
    FailPlausibility,
    /// <summary>Force dice failure.</summary>
    FailDiceRoll,
    /// <summary>Force dice success.</summary>
    Succeed,
    /// <summary>Prompt for each dice roll individually (original behavior).</summary>
    Custom,
    /// <summary>Run the RNG normally with no override; debug mode stays active for the next decision.</summary>
    Auto
}

/// <summary>
/// Global debug mode that overrides dice rolls with console prompts.
/// Activated by the --debug CLI flag.
/// When active, dice rolls prompt the user via the system console to choose the outcome.
/// (It once overrode the item critic's evaluations too; no model decides anything now.)
/// </summary>
public static class DebugMode
{
    /// <summary>Whether debug mode is active (console decision overriding).</summary>
    public static bool IsActive { get; set; } = false;

    /// <summary>Whether the LLM and scene viewer windows should be shown.</summary>
    public static bool ShowViewers { get; set; } = false;

    /// <summary>Current strategy for the action being executed.</summary>
    public static DebugStrategy CurrentStrategy { get; private set; } = DebugStrategy.Custom;

    /// <summary>
    /// Set the strategy without prompting. Used by <c>--cli</c> (the <c>strategy</c> command) so an
    /// automated run can pin an action's outcome up front instead of answering console prompts.
    /// </summary>
    public static void SetStrategy(DebugStrategy strategy) => CurrentStrategy = strategy;

    /// <summary>
    /// Parse a strategy name accepted by the CLI <c>strategy</c> command.
    /// Returns null when the name is not recognised.
    /// </summary>
    public static DebugStrategy? ParseStrategy(string name) => name.Trim().ToLowerInvariant() switch
    {
        "fail-plausibility" or "failplausibility" => DebugStrategy.FailPlausibility,
        "fail-dice" or "faildice" or "fail"       => DebugStrategy.FailDiceRoll,
        "succeed" or "success" or "pass"          => DebugStrategy.Succeed,
        "custom"                                  => DebugStrategy.Custom,
        "auto"                                    => DebugStrategy.Auto,
        _                                         => null,
    };

    /// <summary>
    /// True when console prompts must not block. Under <c>--cli</c> stdin belongs to the command
    /// driver, so a blocking <see cref="Console.ReadLine"/> from a background LLM task would steal
    /// commands and deadlock the run. In that case the preset <see cref="CurrentStrategy"/> answers
    /// every decision instead, and <see cref="DebugStrategy.Custom"/> degrades to letting the
    /// RNG decide.
    /// </summary>
    private static bool NonInteractive => Cli.CliMode.IsActive;

    /// <summary>True when the current strategy is Auto — the RNG runs normally, no override.</summary>
    public static bool IsAutoStrategy => CurrentStrategy == DebugStrategy.Auto;

    /// <summary>
    /// Print all available actions and their outcomes to the console.
    /// Called before the user clicks an action so they know what each one does.
    /// </summary>
    public static void PrintAvailableActions(List<ParsedNarrativeAction> actions)
    {
        Console.ForegroundColor = ConsoleColor.Magenta;
        Console.WriteLine();
        Console.WriteLine("[DEBUG] ═══ Available Actions ═══");
        for (int i = 0; i < actions.Count; i++)
        {
            var a = actions[i];
            string outcomeType = a.PreselectedOutcome?.GetType().Name ?? "???";
            string outcomeDesc = a.PreselectedOutcome?.DisplayName ?? "unknown";
            Console.WriteLine($"  {i + 1}) {a.ActionText}");
            Console.WriteLine($"     Modus Mentis: {a.ActionModusMentisId}  |  Outcome: {outcomeType} → {outcomeDesc}");
        }
        Console.WriteLine("[DEBUG] ═════════════════════════");
        Console.ResetColor();
    }

    /// <summary>
    /// Prompt the user to choose an overall debug strategy for the current action.
    /// Must be called at the start of ExecuteActionPhaseAsync.
    /// </summary>
    public static void PromptActionStrategy(string actionText, string outcomeSummary)
    {
        // Under --cli the strategy is preset by the `strategy` command; never block on stdin.
        if (NonInteractive)
        {
            Cli.CliMode.Emit($"action-strategy {CurrentStrategy} action=\"{actionText}\" outcome=\"{outcomeSummary}\"");
            return;
        }

        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine();
        Console.WriteLine($"[DEBUG] ═══ VerbAction Strategy ═══");
        Console.WriteLine($"  Action:  {actionText}");
        Console.WriteLine($"  Outcome: {outcomeSummary}");
        Console.WriteLine();
        Console.WriteLine($"  1) Fail plausibility  (leftover: nothing checks plausibility now, the dice pass)");
        Console.WriteLine($"  2) Fail dice roll     (force dice failure)");
        Console.WriteLine($"  3) Succeed            (dice succeeds)");
        Console.WriteLine($"  4) Custom             (answer each dice roll individually)");
        Console.WriteLine($"  5) Auto               (run normally, no override)");
        Console.Write($"  Choice [1-5]: ");
        Console.ResetColor();

        while (true)
        {
            var input = Console.ReadLine()?.Trim();
            switch (input)
            {
                case "1":
                    CurrentStrategy = DebugStrategy.FailPlausibility;
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"  → Strategy: Fail Plausibility");
                    Console.ResetColor();
                    return;
                case "2":
                    CurrentStrategy = DebugStrategy.FailDiceRoll;
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"  → Strategy: Fail Dice Roll");
                    Console.ResetColor();
                    return;
                case "3":
                    CurrentStrategy = DebugStrategy.Succeed;
                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine($"  → Strategy: Succeed");
                    Console.ResetColor();
                    return;
                case "4":
                    CurrentStrategy = DebugStrategy.Custom;
                    Console.ForegroundColor = ConsoleColor.Cyan;
                    Console.WriteLine($"  → Strategy: Custom (per-node prompts)");
                    Console.ResetColor();
                    return;
                case "5":
                    CurrentStrategy = DebugStrategy.Auto;
                    Console.ForegroundColor = ConsoleColor.DarkGray;
                    Console.WriteLine($"  → Strategy: Auto (running normally)");
                    Console.ResetColor();
                    return;
                default:
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.Write($"  Invalid. Enter 1-5: ");
                    Console.ResetColor();
                    break;
            }
        }
    }

    /// <summary>
    /// Prompt the user to choose whether a dice roll succeeds or fails.
    /// Returns true for success, false for failure.
    /// Only called when CurrentStrategy is Custom.
    /// <para>
    /// The roll being overridden is <paramref name="numberOfDice"/> d6 needing
    /// <paramref name="difficulty"/> sixes — that is the whole model, so those are the numbers
    /// shown. Nothing else weighs on the outcome.
    /// </para>
    /// </summary>
    public static bool PromptDiceRoll(string actionText, int numberOfDice, int difficulty)
    {
        string odds = $"{numberOfDice} dice, need {difficulty} six{(difficulty == 1 ? "" : "es")}";

        // No stdin under --cli: succeed by default so a scripted run makes progress. Pin the
        // outcome explicitly with `strategy succeed` / `strategy fail-dice`.
        if (NonInteractive)
        {
            Cli.CliMode.Emit($"dice-roll auto=success ({odds}) (use `strategy fail-dice` to force failure)");
            return true;
        }

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine();
        Console.WriteLine($"[DEBUG] Dice Roll");
        Console.WriteLine($"  Action: {actionText}");
        Console.WriteLine($"  Roll: {odds}");
        Console.WriteLine($"  1) Success");
        Console.WriteLine($"  2) Failure");
        Console.Write($"  Choice [1/2]: ");
        Console.ResetColor();

        while (true)
        {
            var input = Console.ReadLine()?.Trim();
            if (input == "1" || input?.Equals("success", StringComparison.OrdinalIgnoreCase) == true)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"  → Success (forced)");
                Console.ResetColor();
                return true;
            }
            if (input == "2" || input?.Equals("failure", StringComparison.OrdinalIgnoreCase) == true || 
                input?.Equals("fail", StringComparison.OrdinalIgnoreCase) == true)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"  → Failure (forced)");
                Console.ResetColor();
                return false;
            }

            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.Write($"  Invalid. Enter 1 or 2: ");
            Console.ResetColor();
        }
    }

    /// <summary>
    /// Returns the dice roll override based on the current strategy.
    /// For non-Custom strategies, returns the auto-answer without prompting.
    /// </summary>
    public static bool GetDiceRollOverride(string actionText, int numberOfDice, int difficulty)
    {
        switch (CurrentStrategy)
        {
            case DebugStrategy.FailDiceRoll:
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"  [AUTO] Dice: Failure (fail dice strategy)");
                Console.ResetColor();
                return false;

            case DebugStrategy.Succeed:
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"  [AUTO] Dice: Success (succeed strategy)");
                Console.ResetColor();
                return true;

            case DebugStrategy.FailPlausibility:
                // Shouldn't normally reach dice roll with this strategy, but auto-pass if we do
                return true;

            case DebugStrategy.Custom:
            default:
                return PromptDiceRoll(actionText, numberOfDice, difficulty);
        }
    }
}
