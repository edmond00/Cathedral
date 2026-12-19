#nullable disable
// What the game asks a portrait for: a person's seven arguments and their walk of life, a beast's kind, a plate.
namespace Cathedral.Game.PortraitArt;

public enum Sex { M, F }
public enum AgeBand { Young, Adult, Old }
public enum SkinColor { White, Bronze, Dark, Pink, Pale }
public enum EyeColor { Black, Mauve, Golden, Yellow, Purple }
public enum HairColor { Bronze, White, Grey, Black, Blond }
public enum HairShape { Curly, Wavy, Straight }
public enum EyeShape { Slanted, Round, Almond }

/// <summary>What a player (or the game) says of a person: the seven arguments of the human generator, and the walk
/// of life that chooses what they wear and hold.</summary>
public sealed record HumanArgs(Sex Sex, AgeBand Age, SkinColor Skin, EyeColor Eyes, HairColor Hair, HairShape HairShape, EyeShape EyeShape)
{
    /// <summary>Age on a continuous scale, 0 (about sixteen) to 1 (past seventy); null takes the band's anchor.</summary>
    public float? Age01 { get; init; }
    /// <summary>Hair turns toward grey as the age rises (the aging of a character in play); off, the colour is the argument's.</summary>
    public bool Greying { get; init; }
    /// <summary>The sitter's walk of life (<see cref="Wardrobe.Outfits"/>): headgear, pose, collar and trinket are drawn
    /// from its outfit alone. Null draws from the whole wardrobe, as for the protagonist.</summary>
    public Role? Role { get; init; }
    /// <summary>A headgear asked for outright, whatever the seed and the role would draw (the tool's `garb=`); a plate
    /// is bare-headed all the same.</summary>
    internal Headgear? Garb { get; init; }

    public float AgeValue => Age01 ?? Age switch { AgeBand.Young => 0.12f, AgeBand.Adult => 0.45f, _ => 0.9f };
}

/// <summary>The beasts and reptiles the kit can draw, one for each species a party member can be but a person.</summary>
public enum Kind
{
    Wolf, Fox, Cat, Dog, Bear, Boar, Lion, Tiger, Jaguar, Puma, SnowLeopard, Hyena, Warthog,
    Crocodile, GiantMonitor, HornedLizard, CaveLizard, Carnotaurus, Stegosaurus, Triceratops, Ankylosaurus,
}

/// <summary>
/// An ethnographic plate: the species screen's composition, the same for every people so the screen reads as the
/// pages of one atlas. Square to the viewer under the same high window, nothing held, nothing worn but the hair, on a
/// dark ground in a ruled window, <c>PL. n</c> over it and the people's name under it. Only the person stays.
/// </summary>
public sealed class Plate
{
    /// <summary>The plate's number, from 1, printed as a roman numeral.</summary>
    public int Number;
    /// <summary>What is printed under the window: the people's name.</summary>
    public string Caption;
}
