using OpenTK.Mathematics;
using Cathedral.Terminal;
using Cathedral.Game.Narrative;
using Cathedral.Game.Narrative.Work;
using Cathedral.Game.Npc;

namespace Cathedral.Game.Management;

/// <summary>
/// Work menu, opened after a successful request-job dialogue: how long to work, and the coins and
/// modus-mentis XP the stint would earn (and which unknown skills it would let them learn). The slider,
/// the time-passing beat and the results box are <see cref="StintMenuRenderer"/>'s.
/// </summary>
public sealed class WorkMenuRenderer : StintMenuRenderer
{
    private const int MinDays = 30;
    private const int MaxDays = 1800;

    private readonly Protagonist _protagonist;
    private readonly NpcEntity   _npc;
    private readonly Job         _job;
    private WorkOutcome? _result;

    public WorkMenuRenderer(TerminalHUD terminal, Protagonist protagonist, NpcEntity npc, Job job)
        : base(terminal, MinDays, MaxDays, arrowStepDays: 10, startAt: MinDays)
    {
        _protagonist = protagonist;
        _npc         = npc;
        _job         = job;
    }

    protected override string IdPrefix     => "work";
    protected override string ConfirmId    => "confirm";
    protected override string ConfirmLabel => "[ Start work ]";

    protected override IReadOnlyList<(string, Vector4)> Heading()
        => new[] { ($"Working for {NpcLabelResolver.ShortLabel(_npc)} as {_job.WithArticle()}", Title) };

    protected override string Question        => "How long will you work?";
    protected override string ForecastCaption => "you would earn";
    protected override string PassingTitle    => $"You work as {_job.WithArticle()} for {NpcLabelResolver.ShortLabel(_npc)}…";
    protected override string DoneTitle       => $"— {DaysText(_days)} of work done —";

    protected override IReadOnlyList<(string, Vector4)> Forecast()
    {
        var preview = WorkOutcome.Preview(_job, _days, _protagonist);
        var lines = new List<(string, Vector4)>
        {
            preview.Coins > 0 ? (CoinsText(preview), preview.Coin.Color) : ("no coin yet — work longer", Disabled),
            ("", Value),   // blank row between the salary and the skill list
        };
        foreach (var s in preview.Skills) lines.Add((PreviewSkillLine(s), SkillColor(s)));
        return lines;
    }

    protected override void ApplyOutcome()
        => _result = WorkOutcome.Apply(_job, _days, _protagonist, _protagonist.Party);

    protected override IReadOnlyList<(string, Vector4)> Results()
    {
        var lines = new List<(string, Vector4)>();
        if (_result!.Coins > 0)
            lines.Add(($"Earned {CoinsText(_result)}", _result.Coin.Color));
        foreach (var s in _result.Skills)
        {
            lines.Add((ResultSkillLine(s), SkillColor(s)));
            if (s.Dropped != null)
                lines.Add(($"(you set aside {s.Dropped.DisplayName} to make room)", Disabled));
        }
        return lines;
    }

    private static string CoinsText(WorkOutcome o)
        => $"{o.Coins}{o.Coin.Glyph} ({(o.Coins == 1 ? o.Coin.Name : o.Coin.Plural)})";

    private static string PreviewSkillLine(WorkMmResult s)
    {
        if (s.WasKnown)
        {
            string lvl = s.AtMaxLevel ? " (at mastery)"
                       : s.LevelsGained > 0 ? $" → +{s.LevelsGained} level{(s.LevelsGained == 1 ? "" : "s")}" : "";
            return $"{s.DisplayName}: +{s.XpGained} xp{lvl}";
        }
        return s.Learned
            ? $"{s.DisplayName}: would be learned (level 1)"
            : $"{s.DisplayName}: +{s.XpGained} xp — too little to learn yet";
    }

    private static string ResultSkillLine(WorkMmResult s)
    {
        if (s.WasKnown)
        {
            string lvl = s.LevelsGained > 0 ? $" — gained {s.LevelsGained} level{(s.LevelsGained == 1 ? "" : "s")}" : "";
            return $"{s.DisplayName}: +{s.XpGained} xp{lvl}";
        }
        return s.Learned
            ? $"{s.DisplayName}: learned! (level 1)"
            : $"{s.DisplayName}: nothing learned";
    }

    private static Vector4 SkillColor(WorkMmResult s)
    {
        if (!s.WasKnown) return s.Learned ? Good : Disabled;
        return s.LevelsGained > 0 ? Good : Value;
    }
}
