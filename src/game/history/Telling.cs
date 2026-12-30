using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Cathedral.Game.History;

/// <summary>
/// An event as somebody says it aloud, long after: in the past tense, in whole sentences, with no
/// date and nothing in brackets. "The Kingdom of Varsk broke away from the Duchy of Yr. It began with a
/// regent's revolt."
///
/// <para><see cref="HistoricEvent.Describe"/> is the chronicle's entry, in the present tense, and
/// the world's fingerprint is taken from it, so it is never reworded for how it sounds: this is where
/// speech is written. Whatever a person or a mind says of an event comes from here
/// (<c>AskOfHistoryTree</c>, <c>HistoricalMinds.SaidOf</c>, the personas of the minds of history).</para>
///
/// <para>An event with fields of its own is told from them. One that carries its sentence as text
/// (<see cref="FaithPresenceEvent"/>, <see cref="ChronicleEvent"/> and their like, the lore's among them)
/// has that sentence put in the past (<see cref="Past"/>) from a table of the verbs those sentences
/// use. A verb the table does not know stays in the present, which <c>--history-audit</c> reports.</para>
/// </summary>
public static class Telling
{
    /// <summary>What happened, as it is told.</summary>
    public static string Of(HistoricEvent e) => Sentences(e switch
    {
        BirthEvent b => b.Figure.Parents.Count == 0
            ? $"{b.Figure.FullName} was born."
            : $"{b.Figure.FullName} was born to {Names.List(b.Figure.Parents.Select(p => p.Name).ToList())}.",
        DeathEvent d            => Death(d),
        AccessionEvent a        => $"{a.Figure.FullName} became {Office(a)}.",
        MarriageEvent m         => $"{m.A.Name} married {m.B.Name}.",
        FactionFoundedEvent f   => Founded(f.Faction.Name, f.Faction.Founder?.Name),
        FactionDissolvedEvent f => $"{f.Faction.Name} came to an end. {Ending(f)}",
        RealmSplitEvent s       => $"{s.Breakaway.Name} broke away from {s.From.Name}. It began with {Cause(s.Why)}.",
        TerritoryEvent t        => Territory(t),
        WarStartedEvent w       => $"{Sides(w.War.Attackers)} went to war with {Sides(w.War.Defenders)} {Reason(w.Why)}.",
        BattleEvent b           => b.Victor == null
            ? "It was fought to the end of the day, and neither side won it."
            : $"{b.Victor.Name} beat {b.Loser?.Name ?? "everybody who stood against them"} there.",
        WarEndedEvent w         => w.War.Outcome switch
        {
            WarOutcome.AttackerWon => $"{Sides(w.War.Attackers)} won it, and {Sides(w.War.Defenders)} lost.",
            WarOutcome.DefenderWon => $"{Sides(w.War.Defenders)} won it, and {Sides(w.War.Attackers)} lost.",
            WarOutcome.WhitePeace  => "It ended with nothing won by anybody.",
            _                      => "It ended, and nobody could say who had won.",
        },
        ReligionFoundedEvent r  => Founded(r.Religion.Name, r.Religion.Founder?.Name)
                                 + (r.Religion.Parent == null ? "" : $" It broke with {r.Religion.Parent.Name}."),
        ReligiousChangeEvent r  => Faith(r),
        FaithPresenceEvent f    => Past(f.Text),
        OrganisationEvent o     => Past(o.Text),
        PlaceFoundedEvent p     => Founded(p.Place.Name, p.By?.Name, p.RegionName)
            // "the castle of Yr", "the burial field of Oxeel": the name says what it is already.
            + (p.Place.Name.StartsWith("the ", StringComparison.Ordinal) ? "" : $" It was {WithArticle(Kind(p.Place.Kind))}."),
        PlaceRuinedEvent p      => p.How.StartsWith("a ", StringComparison.Ordinal) || p.How.StartsWith("an ", StringComparison.Ordinal)
            ? $"{p.Place.Name} fell into ruin after {p.How}."
            : $"{p.Place.Name} {Was(p.Place.Name)} {p.How}, and nobody built there again.",
        ImperialEvent i         => Past(i.Detail),
        ChronicleEvent c        => Past(c.Text),
        ExpeditionArrivedEvent x => Landing(x),
        _                       => Past(e.Describe()),
    });

    /// <summary>
    /// What it is called when it is spoken of: the title its art bears, a long list of lands cut
    /// short, and never a date.
    /// </summary>
    public static string NameOf(HistoricEvent e) => e is TerritoryEvent t ? $"the Taking of {Lands(t)}" : Iconography.TitleOf(e);

    /// <summary>What it is about, as it is spoken of (<see cref="Opinions.ObjectOf"/> without the round that tells two alike apart in a list).</summary>
    public static string ObjectOf(HistoricEvent e) => e is TerritoryEvent t ? Lands(t) : Opinions.BareObject(e);

    // ── Events told from their fields ───────────────────────────────────────────

    private static string Death(DeathEvent d)
    {
        string who = d.Figure.FullName;
        return d.Cause switch
        {
            DeathCause.Natural     => $"{who} died of old age.",
            DeathCause.Illness     => $"{who} died of an illness.",
            DeathCause.Battle      => d.Killer == null ? $"{who} was killed in battle." : $"{d.Killer.Name} killed {who} in battle.",
            DeathCause.Murder      => d.Killer == null ? $"{who} was murdered." : $"{d.Killer.Name} murdered {who}.",
            DeathCause.Execution   => $"{who} was put to death.",
            DeathCause.Accident    => $"{who} died in an accident.",
            DeathCause.Plague      => $"{who} died of the plague.",
            DeathCause.BuriedAlive => $"{who} was buried alive.",
            DeathCause.Fire        => $"{who} died in a fire.",
            DeathCause.Hatching    => $"{who} died the day the world hatched.",
            _                      => $"{who} died, and nobody says how.",
        };
    }

    /// <summary>"King of Varsk", "First Magistrate of the Republic of Yr"; a title that says of what already is left alone.</summary>
    private static string Office(AccessionEvent a)
    {
        if (a.Title.Contains(" of ", StringComparison.Ordinal)) return a.Title;
        return a.Office is Realm { Government: Government.Kingdom or Government.Principality or Government.Duchy } realm
            ? $"{a.Title} of {Generation.RealmGenerator.ShortName(realm)}"
            : $"{a.Title} of {a.Office.Name}";
    }

    private static string Founded(string what, string? by, string? where = null)
    {
        string at = where == null ? "" : $" in {where}";
        return by == null ? $"{what} {Was(what)} founded{at}." : $"{by} founded {what}{at}.";
    }

    /// <summary>How something ended, as a sentence after "came to an end".</summary>
    private static string Ending(FactionDissolvedEvent f)
    {
        string how = Past(f.How);
        // "its hall burnt and never rebuilt": a clause that leaves its verb out is given it.
        var bare = BareClause.Match(how);
        if (bare.Success) return $"{bare.Groups[1].Value} {Was(bare.Groups[1].Value)} {bare.Groups[2].Value}.";
        if (how == "became independent" && f.AbsorbedBy is { } heir) return $"It went on as {heir.Name}.";
        // "its members drifted…", "without word from Pyr, it…": a sentence. Anything else is what was done to it.
        if (Regex.IsMatch(how, "^(its?|without) ")) return $"{how}.";
        string it = Was(f.Faction.Name) == "were" ? "they were" : "it was";
        if (f.AbsorbedBy is not { } by) return $"{it} {how}.";
        return how.Contains(by.Name, StringComparison.Ordinal) ? $"{it} {how}." : $"{it} {how} by {by.Name}.";
    }

    private static readonly Regex BareClause = new("^(its [a-z]+) ((?:burnt|buried) .+)$");

    /// <summary>"was" or "were", for a name: "the forges of Yr", "the Doubee Gods" and "the Knights of Lou" are many.</summary>
    private static string Was(string name)
    {
        string head = name.Split(new[] { " of ", " at ", ", " }, 2, StringSplitOptions.None)[0];
        bool native = !head.Contains(' ');   // a coined name standing alone is one place, whatever it ends in
        return !native && head.EndsWith('s') && !head.EndsWith("ss", StringComparison.Ordinal) ? "were" : "was";
    }

    /// <summary>A cause said after "began with", where the chronicle's own words would not follow.</summary>
    private static string Cause(string why) => why switch
    {
        "the distant marches"       => "marches too far from the throne to be held",
        "the old kingdoms restored" => "a wish for the old kingdoms",
        _                           => Past(why),
    };

    private static string Territory(TerritoryEvent t)
    {
        string land = Lands(t), to = t.Gainer.Name;
        if (t.Loser is not { } loser) return $"{to} settled {land}.";
        return t.How switch
        {
            "by conquest"        => $"{to} took {land} from {loser.Name} by force.",
            "united by marriage" => $"{land} passed from {loser.Name} to {to} by a marriage.",
            "reconquered"        => $"{to} took {land} back from {loser.Name}.",
            "submitted"          => $"{loser.Name} gave {land} up to {to} without a fight.",
            _                    => $"{to} took {land} from {loser.Name}.",
        };
    }

    /// <summary>The lands that changed hands; past three, the first two and how many more.</summary>
    private static string Lands(TerritoryEvent t)
    {
        if (t.RegionNames.Count <= 3) return Names.List(t.RegionNames);
        int more = t.RegionNames.Count - 2;
        return $"{t.RegionNames[0]}, {t.RegionNames[1]} and {(more < Numbers.Length ? Numbers[more] : "many")} other lands";
    }

    private static readonly string[] Numbers = { "no", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve" };

    private static string Sides(IEnumerable<HistoricFaction> side) => Names.List(side.Select(f => f.Name).ToList());

    /// <summary>"over a stolen bride", "to take back what broke away", "for the salt of Osk".</summary>
    private static string Reason(string why)
    {
        if (why == "a raid answered") return "in answer to a raid";
        if (why == "the imperial conquest") return "in the imperial conquest";
        string past = Past(why);
        return Leads(past) ? past : $"over {past}";
    }

    /// <summary>Whether a clause already begins with the word that ties it to the sentence before.</summary>
    private static bool Leads(string s) => Regex.IsMatch(s, "^(to|for|by|at|in|after|against) ");

    private static string Faith(ReligiousChangeEvent r)
    {
        string how = Past(r.How).Replace(r.Faction.Name, "it", StringComparison.Ordinal);
        string what = r.Proscribed
            ? $"{r.Faction.Name} forbade {r.Religion.Name}"
            : $"{r.Faction.Name} took {r.Religion.Name} for its own";
        // A clause with a verb of its own is a sentence of its own.
        if (HasVerb(how)) return $"{what}. {how}.";
        if (r.Proscribed && how.StartsWith("by ", StringComparison.Ordinal)) return $"{r.Religion.Name} {Was(r.Religion.Name)} forbidden in {r.Faction.Name} {how}.";
        return Leads(how) ? $"{what} {how}." : $"{what}, {how}.";
    }

    private static string Landing(ExpeditionArrivedEvent x)
    {
        string by = x.Expedition.Leader == null ? "" : $" under {x.Expedition.Leader.Name}";
        string where = x.Expedition.Landing != null ? $" at {x.Expedition.Landing.Name}" : x.RegionName == null ? "" : $" in {x.RegionName}";
        string books = x.Expedition.Cargo.Count == 0 ? "" : ", with books aboard";
        return $"{x.Expedition.Name}{by} came down the vortex and landed{where}{books}.";
    }

    private static string Kind(PlaceKind kind) => Regex.Replace(kind.ToString(), "(?<=[a-z])(?=[A-Z])", " ").ToLowerInvariant();

    private static string WithArticle(string s) => ("aeiou".Contains(s[0]) ? "an " : "a ") + s;

    private static readonly Regex SentenceEnd = new(@"(?<=[.?!])\s+");

    /// <summary>Each sentence begins with a capital, though most names begin with "the".</summary>
    private static string Sentences(string s)
        => string.Join(' ', SentenceEnd.Split(s.Trim()).Where(x => x.Length > 0).Select(x => char.ToUpperInvariant(x[0]) + x[1..]));

    // ── Sentences written in the present, put in the past ───────────────────────

    /// <summary>
    /// The verbs the authored sentences use, "present past", the third person first. A base form
    /// ("towns fall", "smugglers land") is converted only where it is a verb: see <see cref="After"/>.
    /// </summary>
    private static readonly Dictionary<string, string> Verbs = Table(
        "is was, are were, has had, have had, does did, do did, will would, can could, cannot could~not, may might, shall should, "
      + "absorbs absorbed, answers answered, becomes became, begins began, betrays betrayed, breaks broke, brings brought, builds built, "
      + "buries buried, burns burnt, captures captured, capitulates capitulated, carries carried, climbs climbed, comes came, "
      + "commissions commissioned, conquers conquered, convenes convened, deals dealt, declares declared, defeats defeated, deposes deposed, "
      + "dies died, digs dug, discovers discovered, draws drew, drinks drank, drives drove, dwindles dwindled, enters entered, fades faded, "
      + "fails failed, falls fell, finds found, follows followed, founds founded, gathers gathered, gets got, gives gave, goes went, grants granted, "
      + "halts halted, hatches hatched, hides hid, holds held, hunts hunted, imprisons imprisoned, initiates initiated, keeps kept, "
      + "kills killed, leads led, leaves left, listens listened, lives lived, marries married, massacres massacred, opens opened, "
      + "pays paid, plants planted, pleases pleased, proclaims proclaimed, purges purged, puts put, raises raised, reaches reached, reads read, "
      + "recognises recognised, refuses refused, retakes retook, returns returned, rides rode, rises rose, rules ruled, sails sailed, "
      + "scatters scattered, seals sealed, sees saw, seizes seized, sells sold, sends sent, settles settled, shakes shook, sights sighted, "
      + "sinks sank, sits sat, spreads spread, stays stayed, stops stopped, submits submitted, survives survived, swears swore, "
      + "sweeps swept, swims swam, takes took, teaches taught, ties tied, vanishes vanished, walks walked, wants wanted, writes wrote, "
      + "outlaws outlawed, sets set, ends ended, lasts lasted, crowns crowned, loses lost, wins won, makes made, tells told, turns turned, burst burst");

    private static readonly Dictionary<string, string> Bases = Table(
        "adopt adopted, become became, begin began, break broke, bring brought, burn burnt, call called, carry carried, come came, complete completed, "
      + "die died, divide divided, drift drifted, drive drove, fail failed, fall fell, fight fought, go went, grow grew, keep kept, kill killed, "
      + "learn learned, leave left, live lived, open opened, raid raided, recant recanted, report reported, sell sold, settle settled, "
      + "sit sat, take took, teach taught, write wrote, bury buried, lose lost, flee fled, build built, find found, hold held, rise rose");

    /// <summary>After one of these a base form is an infinitive or a noun, and stays as it is.</summary>
    private static readonly HashSet<string> After = new(StringComparer.Ordinal)
    {
        "to", "not", "will", "would", "can", "could", "cannot", "may", "might", "shall", "should", "does", "did", "do", "but", "or",
        "a", "an", "the", "his", "her", "its", "their", "no", "of", "for", "in", "by", "with", "from", "is", "are", "was", "were", "be",
        "great", "first", "last", "hard", "second", "own", "daily",
    };

    /// <summary>Verbs only a phrase tells from a noun or another verb: what is found, and what is put in its place.</summary>
    private static readonly (Regex Find, string Put)[] Phrases = new (string, string)[]
    {
        (@"\bin \d{2,}\b", ""),                                          // the round a lore sentence gives
        (@"\bon her 1100th day\b", "on her eleven-hundredth day"),
        (@"\bnames it\b", "named it"),
        (@"\bgalley that rows\b", "galley that rowed"),
        (@"\bWarden(s?) of Mirelle records\b", "Warden$1 of Mirelle recorded"),
        (@"; it goes underground\b", ", which went underground"),
        (@" and is outlawed\b", ", and the empire outlawed it"),
        (@"\bjudges in secret\b", "judged in secret"),
        (@"\bbelow lies\b", "below lay"),
        (@"\blands on\b", "landed on"),
        (@"\bland relics\b", "landed relics"),
        (@"\bsign on\b", "signed on"),
        (@"\bjump ship\b", "jumped ship"),
        (@"\bthey found\b", "they founded"),
        (@"(?<=^|[.] )(Singers [a-z ]+) found\b", "$1 founded"),
        (@"\bthose who knock\b", "those who knocked"),
        (@"\bwear(s)?\b", "wore"),
        (@"\brecant or die\b", "recanted or died"),
        (@"\bno one knows\b", "no one knew"),
        (@"\bnumbers more than\b", "numbered more than"),
    }.Select(p => (new Regex(p.Item1, RegexOptions.IgnoreCase), p.Item2)).ToArray();

    private static readonly Regex Word = new(@"(?<![\p{L}'-])[a-z]+(?![\p{L}'])");

    /// <summary>A sentence written in the present, put in the past.</summary>
    internal static string Past(string s)
    {
        foreach (var (find, put) in Phrases) s = find.Replace(s, put);
        s = Regex.Replace(s, @"\s+(?=[.,;:])", "");

        var sb = new StringBuilder(s.Length + 16);
        int at = 0;
        foreach (Match m in Word.Matches(s))
        {
            sb.Append(s, at, m.Index - at);
            at = m.Index + m.Length;
            sb.Append(Verbs.TryGetValue(m.Value, out var past) && !(m.Value is "have" or "do" or "is" && WordBefore(s, m.Index) == "to") ? past
                    : Bases.TryGetValue(m.Value, out past) && !After.Contains(WordBefore(s, m.Index)) ? past
                    : m.Value);
        }
        return sb.Append(s, at, s.Length - at).ToString();
    }

    private static string WordBefore(string s, int index)
    {
        int end = index;
        while (end > 0 && s[end - 1] == ' ') end--;
        int start = end;
        while (start > 0 && char.IsLetter(s[start - 1])) start--;
        return s[start..end].ToLowerInvariant();
    }

    /// <summary>Words a told sentence may hold that stand in the past and are in neither table's second column.</summary>
    private static readonly HashSet<string> PastForms = new(Verbs.Values.Concat(Bases.Values).Concat(new[]
        { "was", "were", "forbade", "beat", "passed", "murdered", "landed", "founded", "named", "judged", "drifted", "recorded" }), StringComparer.Ordinal);

    private static readonly string[] Finite = { "was", "were", "had", "did", "would", "could" };

    /// <summary>Whether a clause says something happened, rather than naming a thing or a manner: "a ruler converted in secret declared it".</summary>
    private static bool HasVerb(string clause)
        => Regex.Matches(clause, "[a-z]+").Any(m => Finite.Contains(m.Value) || Verbs.ContainsValue(m.Value) && !Participles.Contains(m.Value));

    /// <summary>Past forms the short clauses use as participles ("taught by Nemeth Oraun"), which make no sentence.</summary>
    private static readonly HashSet<string> Participles = new(StringComparer.Ordinal)
        { "taught", "conquered", "scattered", "buried", "burnt", "held", "sent", "taken", "led", "broke", "put", "read", "kept", "founded", "sold", "won", "lost", "told", "made" };

    /// <summary>
    /// What is wrong with a telling, or null: a bracket, a date, a small letter where a sentence begins,
    /// a verb left in the present, or no past verb at all, which is how a verb the tables do not
    /// know shows itself.
    /// </summary>
    internal static string? Fault(string told)
    {
        if (DateOrBracket(told) is { } mark) return mark;
        if (told.Contains("..", StringComparison.Ordinal) || !told.EndsWith('.')) return "is badly stopped";
        foreach (var sentence in SentenceEnd.Split(told))
        {
            if (!char.IsUpper(sentence[0])) return "begins a sentence with a small letter";
            var words = Word.Matches(sentence).Select(m => m.Value).ToList();
            if (words.FirstOrDefault(w => w is not ("have" or "do") && Verbs.TryGetValue(w, out var p) && p != w) is { } present) return $"keeps «{present}» in the present";
            if (words.Count >= 4 && !words.Any(PastForms.Contains)) return $"has no verb the table knows in the past («{sentence}»)";
        }
        return null;
    }

    /// <summary>What no spoken text or name may hold: the chronicle's brackets, its calendar, a number in figures.</summary>
    internal static string? DateOrBracket(string text)
        => text.IndexOfAny(new[] { '(', ')', '[' }) >= 0 ? "holds a bracket"
         : Regex.IsMatch(text, @"\b(FC|AH)\b|\d{2,}") ? "holds a date" : null;

    private static Dictionary<string, string> Table(string pairs)
        => pairs.Split(", ").Select(p => p.Trim().Split(' ')).ToDictionary(p => p[0], p => p[1].Replace('~', ' '), StringComparer.Ordinal);
}
