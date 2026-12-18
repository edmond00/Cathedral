using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Cathedral.Audio.Voice;

namespace Cathedral.Game.Narrative;

/// <summary>
/// The accent every person of a people speaks with (<see cref="VoiceAccent"/>): one of espeak's own
/// English voices for the vowels, the r and the stress (<see cref="Bases"/>), and sound changes over
/// it, as many as fill the budget (<see cref="Changes"/>), drawn for each people of a world from the world's seed.
/// Everything else of a person's voice — speaker, pitch, pace, mood — is still their own
/// (<see cref="NpcVoices"/>): two people of one people sound like two people from one country.
///
/// <para><b>Per world, in the order of its peoples</b> (<see cref="Of"/>), so the same moon gives the
/// same accents in every run and no stream of the game moves: the bases are dealt so a world's peoples
/// use them evenly (the least used first, a people's own draw among them), the changes are drawn from
/// distinct families (no people sounds its "th" two ways), and no two peoples of a world have the same
/// accent: every accent has a change at least, so two peoples on one base still differ. A change that
/// would change nothing on its base is not drawn there (<see cref="Change.Redundant"/>).</para>
///
/// <para><b>An accent costs words, and is filled to a budget</b> (<see cref="Budget"/>): each base and
/// each change carries what it was measured to cost (<see cref="Base.Cost"/>, <see cref="Change.Cost"/>:
/// the share of words a recogniser no longer heard, twelve people's lines read in the stranger's room,
/// December 2026). Changes are drawn, the costlier likelier (they move more sounds), until the accent is
/// within <see cref="Fill"/> of the budget or nothing more fits. The costs add up: drawn accents were
/// heard within a few hundredths of the sum. The bases cost the most (espeak's Scottish and West
/// Midlands voices about 0.17 each, read by a model trained on American speech), so a costly base takes
/// fewer changes. The budget was 0.20 at first (one to three changes, 0.68 of the words heard against
/// 0.88 plain); the developer heard 0.30 and 0.40 and asked for 0.40, which is heard at about 0.53, the
/// worst people at 0.42: what a person says is written on the screen as it is said. A change that drops
/// a sound everywhere (every r) was tried in the probe and left out: it reads as a defect of speech, not
/// an accent.</para>
///
/// <para>Minds have none: they speak with the model's own English, which is what a null accent is.</para>
/// </summary>
public static class PeopleAccents
{
    /// <summary>
    /// One of espeak's English voices (<see cref="File"/>, under <c>espeak-ng-data/lang</c>), and the
    /// share of words it costs read alone (<see cref="Budget"/>).
    /// </summary>
    public sealed record Base(string Key, string File, double Cost, string What);

    /// <summary>
    /// A sound change: espeak <c>replace</c> lines (flags 00 anywhere, 01 at a word's end), and the share
    /// of words it costs on the American base (never under 0.01: what measured nothing still changes a
    /// sound). One change of a <see cref="Family"/> a people.
    /// </summary>
    public sealed record Change(string Key, string Family, double Cost, string[] Rules, string What, string[]? Redundant = null);

    /// <summary>
    /// What an accent may cost, its base and its changes together, in the share of the words a recogniser
    /// heard plain (0.88 in the stranger's room): about 0.53 heard at the mean, 0.42 at the worst.
    /// </summary>
    public const double Budget = 0.40;

    /// <summary>How near the budget an accent is filled: changes are drawn while it costs less than <see cref="Budget"/> less this.</summary>
    public const double Fill = 0.03;

    /// <summary>
    /// espeak's English voices a people's accent is built on. Not its Caribbean and New York voices:
    /// the one too close to a real people's speech to hang on an invented one, the other too close to
    /// the American every mind speaks.
    /// </summary>
    public static readonly Base[] Bases =
    {
        new("us", VoiceAccent.PlainBase, 0.00, "American"),
        new("south", "gmw/en", 0.15, "southern English"),
        new("rp", "gmw/en-GB-x-rp", 0.11, "received English"),
        new("scot", "gmw/en-GB-scotland", 0.17, "Scottish"),
        new("north", "gmw/en-GB-x-gbclan", 0.08, "Lancastrian"),
        new("midland", "gmw/en-GB-x-gbcwmd", 0.17, "West Midlands"),
    };

    /// <summary>
    /// The sound changes, each probed on every base with espeak (it applies on all six but where
    /// <see cref="Change.Redundant"/> says the base already makes it). Phonemes are espeak's English
    /// ones: D and T the two th, V the vowel of "cup", 0 of "lot", aI of "nine", eI of "say", oU and @U of
    /// "go", aU of "now", I of "sit", a of "cat", U of "put", N of "sing".
    /// </summary>
    public static readonly Change[] Changes =
    {
        new("th=t", "th", 0.06, new[] { "00 D d", "00 T t" }, "th as t and d"),
        new("th=s", "th", 0.10, new[] { "00 D z", "00 T s" }, "th as s and z"),
        new("th=f", "th", 0.06, new[] { "00 D v", "00 T f" }, "th as f and v"),
        new("h=0", "h", 0.02, new[] { "00 h NULL" }, "no h", new[] { "midland" }),
        new("w=v", "w", 0.07, new[] { "00 w v", "00 W v" }, "w as v"),
        new("final", "final", 0.05, new[] { "01 d t", "01 z s", "01 v f", "01 b p", "01 g k" }, "a word's last sound unvoiced"),
        new("ng=n", "ng", 0.015, new[] { "01 N n" }, "-ing as -in", new[] { "north" }),
        new("u=o", "strut", 0.01, new[] { "00 V 0" }, "cup as cop"),
        new("u=a", "strut", 0.015, new[] { "00 V a" }, "cup as cap"),
        new("u=oo", "strut", 0.01, new[] { "00 V U" }, "cup as in the north"),
        new("ai=oi", "price", 0.02, new[] { "00 aI OI" }, "nine as noin"),
        new("ai=ah", "price", 0.025, new[] { "00 aI A:" }, "nine as nahn"),
        new("ay=ee", "face", 0.01, new[] { "00 eI i:" }, "say as see"),
        new("ay=e", "face", 0.04, new[] { "00 eI E" }, "say as seh"),
        new("oh=oo", "goat", 0.04, new[] { "00 oU u:", "00 @U u:" }, "go as goo"),
        new("oh=aw", "goat", 0.025, new[] { "00 oU O:", "00 @U O:" }, "go as gaw"),
        new("ow=oo", "mouth", 0.01, new[] { "00 aU u:" }, "house as hoose"),
        new("i=ee", "kit", 0.02, new[] { "00 I i" }, "sit as seat"),
        new("a=e", "trap", 0.01, new[] { "00 a E" }, "cat as ket"),
        new("oo=uu", "foot", 0.045, new[] { "00 U u:" }, "put as poot"),
        new("l=w", "l", 0.01, new[] { "01 l w" }, "a word's last l as w"),
    };


    private static readonly ConditionalWeakTable<People, VoiceAccent> Cache = new();
    private static readonly object Gate = new();

    /// <summary>The accent of <paramref name="people"/>'s persons; null for nobody of a people (the plain voice).</summary>
    public static VoiceAccent? For(People? people)
    {
        if (people == null) return null;
        lock (Gate)
        {
            if (Cache.TryGetValue(people, out var known)) return known;
            var world = Peoples.Of(people.WorldSeed);
            // The world's very list (Peoples.Of keeps one a world); a people that is not in it is given one alone.
            bool ofWorld = people.Index < world.Count && ReferenceEquals(world[people.Index], people);
            var accents = Of(ofWorld ? world : new[] { people }, people.WorldSeed);
            var list = ofWorld ? world : new[] { people };
            for (int i = 0; i < list.Count; i++) Cache.AddOrUpdate(list[i], accents[i]);
            return Cache.TryGetValue(people, out var a) ? a : null;
        }
    }

    /// <summary>
    /// The accents of a world's peoples, in their order: bases dealt evenly, changes of distinct families
    /// filled to the budget, no two alike. A pure function of the world's seed.
    /// </summary>
    public static IReadOnlyList<VoiceAccent> Of(IReadOnlyList<People> peoples, int worldSeed)
    {
        var rng = GameRng.ForWorld(worldSeed, "peoples-voice");
        var used = new int[Bases.Length];
        var seen = new HashSet<string>();
        var result = new List<VoiceAccent>(peoples.Count);
        foreach (var _ in peoples)
        {
            int least = used.Min();
            var fewest = Enumerable.Range(0, Bases.Length).Where(b => used[b] == least).ToArray();
            int bi = fewest[rng.Next(fewest.Length)];
            used[bi]++;
            var b = Bases[bi];
            VoiceAccent accent;
            int tries = 0;
            do accent = Draw(b, rng);
            while (!seen.Add(accent.Id) && ++tries < 64);
            result.Add(accent);
        }
        return result;
    }

    /// <summary>
    /// One accent on <paramref name="b"/>: changes, each from a family not yet taken that fits what is
    /// left of the budget, the costlier likelier, until it is within <see cref="Fill"/> of the budget.
    /// </summary>
    private static VoiceAccent Draw(Base b, Random rng)
    {
        var chosen = new List<Change>();
        double left = Budget - b.Cost;
        while (chosen.Count == 0 || left > Fill + 1e-9)
        {
            var open = Changes.Where(c => c.Cost <= left + 1e-9
                                          && chosen.All(o => o.Family != c.Family)
                                          && !(c.Redundant?.Contains(b.Key) ?? false)).ToArray();
            if (open.Length == 0) break;
            double r = rng.NextDouble() * open.Sum(c => c.Cost);
            var pick = open[^1];
            foreach (var c in open) { if (r < c.Cost) { pick = c; break; } r -= c.Cost; }
            chosen.Add(pick);
            left -= pick.Cost;
        }
        var keys = chosen.Select(c => c.Key).OrderBy(k => k, StringComparer.Ordinal).ToList();
        var rules = chosen.OrderBy(c => c.Key, StringComparer.Ordinal).SelectMany(c => c.Rules).ToList();
        return new VoiceAccent($"{b.Key}:{string.Join(",", keys)}", b.File, rules);
    }

    /// <summary>What <paramref name="a"/> costs, its base and its changes (<see cref="Budget"/>); NaN for an accent not of the catalogue.</summary>
    public static double CostOf(VoiceAccent a)
    {
        var parts = a.Id.Split(':', 2);
        var b = Bases.FirstOrDefault(x => x.Key == parts[0]);
        if (b == null) return double.NaN;
        double cost = b.Cost;
        foreach (var k in (parts.Length > 1 ? parts[1] : "").Split(',', StringSplitOptions.RemoveEmptyEntries))
            cost += Changes.FirstOrDefault(c => c.Key == k)?.Cost ?? double.NaN;
        return cost;
    }

    /// <summary>
    /// The accent an id names ("rp:h=0,l=w", "scot:" for a base alone), as <see cref="Draw"/> would build
    /// it; null for a base or a change the catalogue lacks. For the tools that compare accents.
    /// </summary>
    public static VoiceAccent? Parse(string id)
    {
        var parts = id.Split(':', 2);
        var b = Bases.FirstOrDefault(x => x.Key == parts[0]);
        if (b == null) return null;
        var keys = (parts.Length > 1 ? parts[1] : "").Split(',', StringSplitOptions.RemoveEmptyEntries)
            .OrderBy(k => k, StringComparer.Ordinal).ToList();
        var chosen = keys.Select(k => Changes.FirstOrDefault(c => c.Key == k)).ToList();
        if (chosen.Any(c => c == null)) return null;
        return new VoiceAccent($"{b.Key}:{string.Join(",", keys)}", b.File, chosen.SelectMany(c => c!.Rules).ToList());
    }

    /// <summary>
    /// What is wrong with the accents, for <c>--voice-audit</c>: the catalogue, and the accents of the
    /// worlds <paramref name="worldSeeds"/> name (distinct within each, a base of the catalogue, a change
    /// at least, within the budget, none on a base that already makes it). With <paramref name="espeakData"/>,
    /// also that every base is a voice of espeak's data. Empty when all is well.
    /// </summary>
    public static List<string> Audit(IEnumerable<int> worldSeeds, string? espeakData)
    {
        var problems = new List<string>();
        foreach (var g in Bases.GroupBy(b => b.Key).Where(g => g.Count() > 1)) problems.Add($"accent base {g.Key} twice");
        foreach (var g in Changes.GroupBy(c => c.Key).Where(g => g.Count() > 1)) problems.Add($"accent change {g.Key} twice");
        foreach (var c in Changes)
        {
            if (c.Rules.Length == 0) problems.Add($"accent change {c.Key} changes nothing");
            foreach (var rule in c.Rules)
            {
                var parts = rule.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length != 3 || parts[0] is not ("00" or "01" or "02" or "03"))
                    problems.Add($"accent change {c.Key}: \"{rule}\" is not an espeak replace (flags, phoneme, phoneme)");
            }
            if (c.Cost < 0.01 || c.Cost > Budget) problems.Add($"accent change {c.Key}: a cost of {c.Cost}, not 0.01 to the budget");
            foreach (var r in c.Redundant ?? Array.Empty<string>())
                if (Bases.All(b => b.Key != r)) problems.Add($"accent change {c.Key}: redundant on {r}, which is no base");
        }
        foreach (var b in Bases)
        {
            if (b.Cost < 0 || b.Cost >= Budget) problems.Add($"accent base {b.Key}: a cost of {b.Cost}, not 0 to under the budget");
            else if (Changes.Where(c => !(c.Redundant?.Contains(b.Key) ?? false)).Min(c => c.Cost) > Budget - b.Cost + 1e-9)
                problems.Add($"accent base {b.Key}: no change fits what it leaves of the budget");
        }
        if (espeakData != null)
            foreach (var b in Bases)
                if (!EspeakVoice.HasBase(espeakData, b.File)) problems.Add($"accent base {b.Key}: no {b.File} in espeak's data");

        var byKey = Changes.ToDictionary(c => c.Key);
        foreach (int seed in worldSeeds)
        {
            var peoples = Peoples.Of(seed);
            var accents = Of(peoples, seed);
            foreach (var g in accents.GroupBy(a => a.Id).Where(g => g.Count() > 1))
                problems.Add($"world {seed}: {g.Count()} peoples speak with the one accent {g.Key}");
            var counts = Bases.Select(b => accents.Count(a => a.Base == b.File)).ToArray();
            if (counts.Max() - counts.Min() > 1) problems.Add($"world {seed}: the bases are not dealt evenly ({string.Join(",", counts)})");
            foreach (var a in accents)
            {
                var parts = a.Id.Split(':');
                var b = Bases.FirstOrDefault(x => x.Key == parts[0]);
                if (b == null || b.File != a.Base) { problems.Add($"world {seed}: accent {a.Id} on no base of the catalogue"); continue; }
                var ch = parts[1].Split(',', StringSplitOptions.RemoveEmptyEntries).Select(k => byKey.GetValueOrDefault(k)).ToList();
                if (ch.Count == 0 || ch.Any(c => c == null)) { problems.Add($"world {seed}: accent {a.Id} has an unknown change or none"); continue; }
                double cost = b.Cost + ch.Sum(c => c!.Cost);
                if (cost > Budget + 1e-9) problems.Add($"world {seed}: accent {a.Id} costs {cost:F3}, over the budget of {Budget}");
                if (ch.Select(c => c!.Family).Distinct().Count() != ch.Count) problems.Add($"world {seed}: accent {a.Id} changes one sound twice");
                foreach (var c in ch.Where(c => c!.Redundant?.Contains(b.Key) ?? false))
                    problems.Add($"world {seed}: accent {a.Id} has {c!.Key}, which its base already makes");
            }
        }
        return problems;
    }
}
