using System;
using System.Linq;
using Cathedral.Game.Economy;

namespace Cathedral.Game.Narrative.Work;

/// <summary>
/// A job a master or reeve can hire the player into. A job is an abstract exchange of the player's
/// time (in days) for coins and modus-mentis experience — not a specific task or quest.
///
/// <para>Pay is fixed per job as <see cref="DaysPerBaseCoin"/> — how long the player must work to earn
/// the worth of one base coin, the hidden unit every price is counted in. It is paid in a real coin
/// of the coinage spoken where the job is (<see cref="PayIn"/>): whichever of that coinage's coins
/// comes due no more than every <see cref="MaxDaysPerCoin"/> days, so the wage stays the same worth
/// whatever the coin — "one scute every 72 days" in an imperial town, "one salt cake every 30 days"
/// in a salt realm. Coins earned for a stint of <c>days</c> is <c>floor(days / daysPerCoin)</c>.</para>
///
/// Each job trains exactly three modi mentis, listed most-defining first. The XP a stint grants is
/// front-loaded onto the first skill (see <see cref="WorkOutcome"/>).
/// </summary>
public sealed class Job
{
    /// <summary>A wage paid less often than this is paid in a smaller coin, if the coinage has one.</summary>
    public const float MaxDaysPerCoin = 60f;

    /// <summary>Stable identifier (e.g. "bellows_hand").</summary>
    public string Id { get; }

    /// <summary>Display title used in the request verbatim (e.g. "bellows-hand").</summary>
    public string Title { get; }

    /// <summary>Days that must be worked to earn the worth of one base coin. Never shown.</summary>
    public float DaysPerBaseCoin { get; }

    /// <summary>The three modus-mentis ids this job trains, ordered by importance (first is most defining).</summary>
    public string[] ModusMentisIds { get; }

    public Job(string id, string title, float daysPerBaseCoin, string[] modusMentisIds)
    {
        Id              = id;
        Title           = title;
        DaysPerBaseCoin = daysPerBaseCoin;
        ModusMentisIds  = modusMentisIds;
    }

    /// <summary>
    /// The coin this job pays in under <paramref name="system"/>, and how many days earn one. Among the
    /// coins due often enough (<see cref="MaxDaysPerCoin"/>) one is picked by the job and the coinage,
    /// so the same master pays in the same coin every time; with none, the smallest.
    /// </summary>
    public (Coin Coin, float DaysPerCoin) PayIn(CoinSystem system)
    {
        var due = system.Coins.Where(c => c.Value * DaysPerBaseCoin <= MaxDaysPerCoin).ToList();
        var coin = due.Count == 0 ? system.Smallest : due[(int)(StableHash(Id + "|" + system.Id) % (uint)due.Count)];
        return (coin, coin.Value * DaysPerBaseCoin);
    }

    /// <summary>
    /// The wage in words under <paramref name="system"/>: "a scute a day", "an aquila every 12 days",
    /// "3 pellets a day". Spoken by the master offering the work and read on the routine's card.
    /// </summary>
    public string PayPhrase(CoinSystem system)
    {
        var (coin, daysPerCoin) = PayIn(system);
        if (daysPerCoin < 1f)
        {
            int perDay = Math.Max(1, (int)Math.Floor(1f / daysPerCoin));
            return perDay == 1 ? $"{coin.WithArticle()} a day" : $"{coin.Count(perDay)} a day";
        }
        int days = Math.Max(1, (int)Math.Round(daysPerCoin));
        return days == 1 ? $"{coin.WithArticle()} a day" : $"{coin.WithArticle()} every {days} days";
    }

    /// <summary>A string hash that is the same in every process (<c>string.GetHashCode</c> is not).</summary>
    public static uint StableHash(string s)
    {
        unchecked
        {
            uint h = 2166136261u;
            foreach (char c in s) { h ^= c; h *= 16777619u; }
            return h;
        }
    }

    /// <summary>The indefinite article ("a"/"an") for this job's title.</summary>
    public string Article =>
        Title.Length > 0 && "aeiou".Contains(char.ToLowerInvariant(Title[0])) ? "an" : "a";

    /// <summary>"a bellows-hand" / "an oven-firer" — for the request verbatim.</summary>
    public string WithArticle() => $"{Article} {Title}";
}
