using System;
using System.Collections.Generic;
using System.Linq;
using OpenTK.Mathematics;
using Cathedral.Game.AreaArt;
using Cathedral.Game.Narrative;
using Cathedral.Terminal;
using Cathedral.Terminal.Utils;

namespace Cathedral.Game.Management;

/// <summary>
/// Renders the Semblance management tab: what the selected member looks like and what they are, at
/// a glance — their face (<see cref="PortraitPictures"/>), and beside it the general figures every
/// other tab has one of: name, species, sex, age and the days left, health, the weight carried,
/// vital heat and black bile, beauty and noetic points.
///
/// Layout (cols 17-98): the title rows 1-2, the face framed at the left from row 5, the figures to its
/// right, the look of their people under the face. Every party member has one, a beast included.
/// </summary>
public sealed class SemblanceMenuRenderer
{
    private readonly TerminalHUD _terminal;

    private const int AreaLeft = 17;
    private const int PicX = 20;
    private const int PicY = 6;
    private const int InfoX = PicX + PortraitPictures.CellsW + 4;
    private const int LabelW = 13;

    private static readonly Vector4 TitleColor = Config.Colors.DarkYellowGrey;
    private static readonly Vector4 Label = Config.Colors.DarkGray35;
    private static readonly Vector4 Value = Config.Colors.LightGray75;
    private static readonly Vector4 Head = Config.Colors.BrightYellow;
    private static readonly Vector4 Ground = Config.Colors.Black;

    /// <summary>Whether the face was on screen at the last render; false while it is being drawn.</summary>
    public bool PortraitShown { get; private set; }
    /// <summary>Which picture of the face was drawn last (<see cref="PortraitPictures.Face.Version"/>).</summary>
    public int ShownVersion { get; private set; } = -1;

    public SemblanceMenuRenderer(TerminalHUD terminal) => _terminal = terminal;

    public void Render(PartyMember m)
    {
        _terminal.Text(AreaLeft + 2, 1, "S E M B L A N C E", Head, Ground);
        _terminal.Text(AreaLeft + 2, 2, "what they look like, and what they are", TitleColor, Ground);
        for (int x = AreaLeft + 2; x < 97; x++) _terminal.SetCell(x, 3, '─', Config.Colors.DarkGray35, Ground);

        // The face's frame, a double rule with a gold corner, as an old portrait's.
        _terminal.DrawBox(PicX - 1, PicY - 1, PortraitPictures.CellsW + 2, PortraitPictures.CellsH + 2,
            BoxStyle.Double, Config.Colors.DarkYellowGrey, Ground);

        var lines = Figures(m).ToList();
        int y = PicY;
        _terminal.Text(InfoX, y, m.DisplayName, Head, Ground);
        y += 2;
        foreach (var (label, value) in lines)
        {
            if (label.Length == 0) { y++; continue; }
            _terminal.Text(InfoX, y, label, Label, Ground);
            string v = value.Length > 97 - InfoX - LabelW ? value[..(97 - InfoX - LabelW)] : value;
            _terminal.Text(InfoX + LabelW, y, v, Value, Ground);
            y++;
        }

        // Their people's look, under the face.
        int ly = PicY + PortraitPictures.CellsH + 2;
        if (m.People is { } p)
        {
            _terminal.Text(PicX, ly, $"one of the {p.Name}", TitleColor, Ground);
            _terminal.Text(PicX, ly + 1,
                $"{Word(p.Skin)} skin, {Word(p.Eyes)} {Word(p.EyeShape)} eyes, {Word(p.Hair)} {Word(p.HairShape)} hair",
                Label, Ground);
        }

        // The face last: the half cells show only through cells nothing has written since.
        // Until it is done, the latest frame of its making (ManagementMenuRenderer redraws on each new one).
        var face = PortraitPictures.Show(m);
        PortraitShown = face.Done;
        ShownVersion = face.Version;
        if (face.Art != null) PictureCells.DrawHalves(_terminal, face.Art, PicX, PicY, c => c);
        else _terminal.Text(PicX + 12, PicY + 19, "a face forms...", Config.Colors.DarkGray40, Ground);
    }

    private static string Word<T>(T e) where T : Enum => e.ToString().ToLowerInvariant();

    /// <summary>The figures beside the face, label and value; an empty label is a gap.</summary>
    public static IEnumerable<(string Label, string Value)> Figures(PartyMember m)
    {
        // A human is named by their people alone; the anatomy row already says what body it is.
        string species = m.People?.Name ?? m.Species.DisplayName;
        yield return ("Species", species);
        yield return ("Anatomy", m.AnatomyType.ToString());
        if (m.AnatomyType == AnatomyType.Human)
            yield return ("Sex", Cathedral.Game.Npc.NpcLabelResolver.GenderIsMale(m) ? "male" : "female");
        // In days: the year is no measure of the lore, and its round is not the same length on
        // every world.
        int days = (int)m.GetAgeDays();
        int left = (int)m.GetRemainingLifeDays();
        yield return ("Age", $"{days} days");
        yield return ("Days left", $"about {left}");
        yield return ("", "");
        yield return ("Health", $"{m.CurrentHp} / {m.MaxHp}");
        yield return ("Wounds", m.Wounds.Count == 0 ? "none" : m.Wounds.Count.ToString());
        yield return ("Weight", $"{m.CurrentWeight} / {m.MaxCarryWeight}" + (m.IsOverloaded ? "  overloaded" : ""));
        yield return ("", "");
        yield return ("Vital heat", m.HumorQueues.TotalVitalHeat.ToString());
        yield return ("Black bile", m.HumorQueues.TotalBlackBileCount.ToString());
        yield return ("", "");
        yield return ("Beauty", $"{m.BeautyDice} {(m.BeautyDice == 1 ? "die" : "dice")}");
        yield return ("Noetic", $"{m.MaxNoeticPoints} points");
        yield return ("Minds", $"{m.ModiMentis.Count} held");
        yield return ("Organs", $"{m.BodyParts.Sum(b => b.Score)} points in all");
    }

    /// <summary>What a script reads of the tab: the member, the face, and every figure.</summary>
    public IEnumerable<string> CliLines(PartyMember m)
    {
        yield return $"semblance member=\"{m.DisplayName}\" face={(PortraitShown ? "shown" : "pending")} portrait={m.PortraitSeed}"
                   + $" people=\"{m.People?.Name ?? "-"}\"";
        foreach (var (label, value) in Figures(m))
            if (label.Length > 0) yield return $"semblance {label.ToLowerInvariant().Replace(' ', '-')}=\"{value}\"";
    }
}
