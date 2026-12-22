#nullable disable
// What the game says of a person (its HumanArgs): sex, age, skin, eyes, hair colour, hair shape, eye shape. Each is
// either given (--look "sex=F,skin=dark,...") or drawn from the seed's stream 26, so an unparametred run still varies.
// The values are the game's own (src/game/art/portrait/Human.cs), and so are the tone tables below.
namespace Cathedral.Game.PortraitArt;

sealed class Look
{
    public static readonly string[] Skins = { "white", "bronze", "dark", "pink", "pale" }, EyeColors = { "black", "mauve", "golden", "yellow", "purple" },
        HairColors = { "bronze", "white", "grey", "black", "blond" }, HairShapes = { "curly", "wavy", "straight" },
        EyeShapes = { "slanted", "round", "almond" };

    public string Sex, Age, Skin, Eyes, Hair, HairShape, EyeShape;
    public float? Age01;
    public bool Greying = true;      // hair turns toward grey with the years, as in play
    public bool Bare;                // only headgear that leaves the hair, the ears and the brow seen (a people's plate)
    public Headgear? Garb;            // force a headgear (a test)
    public string Style;             // force a hairstyle (a test)
    public string Frame;             // "near": head and shoulders, to read a face (a test, a plate)
    public int Plate;                // > 0: an ethnographic plate, numbered; the composition is fixed, the person is not
    public string People;            // the name written under a plate
    public Role? Role;               // a walk of life: what it wears and holds is drawn from its outfit alone

    /// <summary>Age on the game's scale (0 about sixteen, 1 past seventy): given, the band's anchor, or the draw.</summary>
    public float AgeOf(float drawn) => Age01 ?? Age switch { "young" => 0.12f, "adult" => 0.45f, "old" => 0.9f, _ => drawn };

    // ---- the game's tone tables (Human.SkinTone, HairTone, Sitter.IrisTone): light, gold, purple
    /// <summary>The skin's light, its hue lit (y, p) and its hue in shadow (sy, sp).</summary>
    public static (float L, float y, float p, float sy, float sp) SkinTone(string s) => s switch
    {
        "white" => (0.78f, 0.22f, 0.0f, 0.0f, 0.28f),
        "bronze" => (0.6f, 0.78f, 0.0f, 0.62f, 0.12f),
        "dark" => (0.34f, 0.55f, 0.0f, 0.4f, 0.22f),
        "pink" => (0.74f, 0.0f, 0.42f, 0.0f, 0.6f),
        _ => (0.9f, 0.02f, 0.08f, 0.0f, 0.34f),
    };

    public static (float L, float y, float p) HairTone(string h, float grey)
    {
        var (L, y, p) = h switch
        {
            "black" => (0.1f, 0.0f, 0.22f),
            "bronze" => (0.45f, 0.9f, 0.0f),
            "blond" => (0.76f, 0.62f, 0.0f),
            "white" => (0.9f, 0.0f, 0.06f),
            _ => (0.52f, 0.0f, 0.0f),
        };
        if (grey > 0) { L += (0.62f + 0.25f * grey - L) * grey; y *= 1 - grey; p *= 1 - grey * 0.7f; }
        return (L, y, p);
    }

    public static (float L, float y, float p) IrisTone(string e) => e switch
    {
        "black" => (0.1f, 0f, 0.12f),
        "mauve" => (0.55f, 0f, 0.5f),
        "golden" => (0.6f, 0.95f, 0f),
        "yellow" => (0.85f, 0.75f, 0f),
        _ => (0.5f, 0f, 1f),
    };

    /// <summary>A hue's family: what a robe must not share with the hair and the skin to keep them apart.</summary>
    public static int Family(float y, float p) => y > 0.3f ? 1 : p > 0.15f ? 2 : 0;     // gold, purple, grey
}
