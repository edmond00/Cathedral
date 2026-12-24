#nullable disable
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.MindArt;

/// <summary>Every proposal the tool draws, in the order of the sheets.</summary>
public static class Proposals
{
    static SymDef S(Sym s) => Symbols.Of(s);

    public static readonly List<Proposal> All = new()
    {
        new("sym-draped", "Draped (new)", "sym_draped", Hue.Gold, Hue.Grey, (v, g) => Frames.Plain(v, g, Frames.Draped)),
        new("sym-rider", "Rider (new)", "sym_rider", Hue.Gold, Hue.Grey, (v, g) => Frames.Plain(v, g, Frames.Rider)),
        new("sym-laureate", "Laureate (new)", "sym_laureate", Hue.Gold, Hue.Grey, (v, g) => Frames.Plain(v, g, Frames.Laureate)),
        new("sym-fallen", "Fallen (new)", "sym_fallen", Hue.Gold, Hue.Grey, (v, g) => Frames.Plain(v, g, Frames.Fallen)),
        new("print", "Print Lore", "print_lore", Hue.Grey, Hue.Gold, (v, g) => Frames.Print(v, g, Frames.Rider, "THE TRUE PORTRAIT", "sold at the sign of the bell")),
        new("mosaic", "Mosaic Lore", "mosaic_lore", Hue.Gold, Hue.Purple, (v, g) => Frames.Mosaic(v, g, Frames.Draped, (0.02f, -0.73f))),
        new("fresco", "Fresco Lore", "fresco_lore", Hue.Grey, Hue.Gold, (v, g) => Frames.Fresco(v, g, Frames.Draped, (0.02f, -0.73f))),
        new("tapestry", "Tapestry Lore", "tapestry_lore", Hue.Gold, Hue.Purple, (v, g) => Frames.Tapestry(v, g, Frames.Rider, S(Sym.Hound))),
        new("ink", "Ink Lore", "ink_lore", Hue.Grey, Hue.Purple, (v, g) => Frames.InkWash(v, g, S(Sym.Bird))),
        new("glass", "Stained Glass Lore", "stained_glass_lore", Hue.Purple, Hue.Gold, (v, g) => Frames.Glass(v, g, Frames.Draped, (0.02f, -0.73f))),
        new("bronze", "Bronze Lore", "bronze_lore", Hue.Gold, Hue.Purple, (v, g) => Frames.Bronze(v, g, Frames.Laureate, "· VICTOR · PATER · PATRIAE ·", "ANNO · I")),
        new("statuary", "Statuary Lore", "statuary_lore", Hue.Grey, Hue.Gold, (v, g) => Frames.Statuary(v, g, Frames.Draped, (0.02f, -0.58f))),
        new("marble", "Marble Lore", "marble_lore", Hue.Grey, Hue.Purple, (v, g) => Frames.Marble(v, g, Frames.Draped)),
        new("relief", "Relief Lore", "relief_lore", Hue.Grey, Hue.Gold, (v, g) => Frames.Relief(v, g, Frames.Draped, Frames.Rider)),
        new("gallery", "Iconology", "iconology", Hue.Gold, Hue.Purple, (v, g) => Frames.Gallery(v, g, Frames.Draped, new[] { Frames.Laureate, S(Sym.Ship), S(Sym.Grapes), S(Sym.Skull) })),
        new("painting", "Painting Lore", "painting_lore", Hue.Gold, Hue.Grey, (v, g) => Frames.Painting(v, g, S(Sym.Ship), "THE DEPARTURE")),

        // The iconography minds: a history piece, its treatment the stance of the image.
        new("ico-praise-crowning", "Iconography of the Crowning of Aedric · praise", "iconography:crowning:aedric", Hue.Gold, Hue.Grey,
            (v, g) => Frames.Triumph(v, g, S(Sym.Crown), Frames.Laureate, "THE CROWNING OF AEDRIC")),
        new("ico-praise-battle", "Iconography of the Battle of Hollowmere · praise", "iconography:battle:hollowmere", Hue.Gold, Hue.Grey,
            (v, g) => Frames.Triumph(v, g, Frames.Rider, Frames.Laureate, "THE VICTORY AT HOLLOWMERE")),
        new("ico-blame-persecution", "Iconography of the Beivgreiv Heresy · blame", "iconography:faith:beivgreiv", Hue.Purple, Hue.Grey,
            (v, g) => Frames.Broadsheet(v, g, Frames.Draped, S(Sym.Flame), "BEHOLD THE HERETIC", "THE BEIVGREIV DISCIPLINE")),
        new("ico-blame-person", "Iconography of Odo the Usurper · blame", "iconography:person:odo", Hue.Purple, Hue.Grey,
            (v, g) => Frames.Broadsheet(v, g, Frames.Rider, S(Sym.Flame), "THE TYRANT UNMASKED", "ODO WHO TOOK THE CROWN")),
        new("ico-grief-death", "Iconography of the Death of Isolde · grief", "iconography:death:isolde", Hue.Grey, Hue.Purple,
            (v, g) => Frames.Epitaph(v, g, Frames.Fallen, S(Sym.Hourglass), S(Sym.Skull), "ISOLDE, QUEEN")),
        new("ico-grief-ruin", "Iconography of the Fall of Marrowgate · grief", "iconography:fall:marrowgate", Hue.Grey, Hue.Purple,
            (v, g) => Frames.Epitaph(v, g, S(Sym.Tower), S(Sym.Hourglass), S(Sym.Skull), "MARROWGATE THAT WAS")),
        new("ico-scorn-person", "Iconography of Odo the Usurper · scorn", "iconography:person:odo-scorn", Hue.Purple, Hue.Grey,
            (v, g) => Frames.Defaced(v, g, Frames.Draped, (0.02f, -0.73f), "ODO THE USURPER")),
        new("ico-scorn-realm", "Iconography of the Kingdom of Vell · scorn", "iconography:realm:vell", Hue.Purple, Hue.Grey,
            (v, g) => Frames.Defaced(v, g, Frames.Laureate, (0.10f, -0.20f), "THE KINGS OF VELL")),
        new("ico-neutral-voyage", "Iconography of the Voyage to the Salt Isles · record", "iconography:voyage:salt", Hue.Grey, Hue.Gold,
            (v, g) => Frames.Chronicle(v, g, new[] { S(Sym.Ship), S(Sym.Wave), S(Sym.Tower) }, S(Sym.Tree), "HERE THEY SAIL FOR THE SALT ISLES")),
        new("ico-neutral-battle", "Iconography of the Battle of Hollowmere · record", "iconography:battle:hollowmere-rec", Hue.Grey, Hue.Gold,
            (v, g) => Frames.Chronicle(v, g, new[] { Frames.Rider, Frames.Fallen, S(Sym.Banner) }, S(Sym.Tree), "HERE THEY FIGHT AT HOLLOWMERE")),
    };
}
