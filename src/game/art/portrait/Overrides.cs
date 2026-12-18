#nullable disable
using System.Collections.Generic;

namespace Cathedral.Game.PortraitArt;

/// <summary>Parts of a portrait the gallery tool can leave out, to judge one addition at a time.</summary>
[System.Flags]
public enum Layer
{
    None = 0,
    Grain = 1, Glitch = 2, Frame = 4, Quirks = 8, Invert = 16,
    /// <summary>The seeded uncanny touches (glowing eyes, an echo, a weeping glitch...).</summary>
    Strange = 32,
    /// <summary>The figure cut in characters (<see cref="Letters"/>); off, it is drawn in its ramps' block shades.</summary>
    Letters = 64,
}

/// <summary>
/// What keeps a portrait legible, each part on its own so the gallery tool can draw one without it (the game
/// draws all of them): <see cref="Pose"/> keeps the head from turning toward a profile and the figure from
/// shrinking to a speck, <see cref="Halo"/> parts the figure from its ground (the ground darkened behind a lit
/// edge, lifted a little behind a dark one), <see cref="Eyes"/> lights the whites of the eyes and the teeth past
/// the gloom, <see cref="Expose"/> takes the face's light as the picture's key, so a dark face is not lost in a
/// brighter ground, frame or head of hair.
/// </summary>
[System.Flags]
public enum Legibility { None = 0, Pose = 1, Halo = 2, Eyes = 4, Expose = 8, All = Pose | Halo | Eyes | Expose }

/// <summary>
/// The dark-fantasy trials (PA_TRY in tools/portrait_art), each on its own so they can be judged one at a time:
/// <see cref="Tenebrism"/> a single hard light and a shadow side lost in the dark, <see cref="Engraving"/> the figure
/// cut in strokes that follow the light (a scratchboard), <see cref="Garb"/> a mantle, a hood, a mail coif or a circlet,
/// <see cref="Grim"/> no smile and no rouge, <see cref="Duotone"/> the picture posterised to four tones of one hue (a
/// photocopied tape cover), <see cref="Nocturne"/> a moon behind the head and a black horizon under it.
/// </summary>
[System.Flags]
public enum Trial { None = 0, Tenebrism = 1, Engraving = 2, Garb = 4, Grim = 8, Duotone = 16, Nocturne = 32 }

/// <summary>What a sitter wears over their shoulders and head under <see cref="Trial.Garb"/>.</summary>
public enum Garb { Mantle, Hood, Coif, Circlet }

/// <summary>How the earlier sculpted bust is shaded (the flat sitter ignores it).</summary>
public enum SculptStyle { Organic, Toon, Soft }

/// <summary>
/// What tools/portrait_art forces on every portrait it draws, to compare one choice at a time across
/// seeds. The game sets none of it: every field left at its default means "as the seed draws it", so
/// a portrait is a pure function of its arguments and its seed.
/// </summary>
public static class Overrides
{
    public static Visage? Face;
    /// <summary>Gaunt (-1) to fat (1).</summary>
    public static float? Build;
    public static Shot? Shot;
    public static Backdrop.Kind? Back;
    /// <summary>How far a sitter's proportions stray from its cast's: 1 is the usual, 2 the extreme.</summary>
    public static float? Spread;
    /// <summary>The head's turn: 0 faces the viewer, the drawn range is about -0.6 to 0.6.</summary>
    public static float? Yaw;
    public static Layer Off;
    /// <summary>These small wrongnesses in place of the drawn ones; null draws them.</summary>
    public static List<Quirk> Quirks;
    public static Frame? Frame;
    /// <summary>The earlier shaded generator, for people and animals.</summary>
    public static bool Sculpt;
    public static SculptStyle Style = SculptStyle.Organic;
    /// <summary>One of the sculpted skin's trial ramps, by letter; null is the kept one.</summary>
    public static char? SkinRamp;
    public static float Sharpen = 0.4f;
    /// <summary>The gloom (<see cref="Look.Gloom"/>) tried in place of the kept one: darkness, vignette, ceiling, muting.</summary>
    public static float? Darkness, Vignette, Ceiling, Muted, Burn;
    /// <summary>The parts of <see cref="Legibility"/> drawn, in place of all of them; null draws all.</summary>
    public static Legibility? Legible;
    /// <summary>The dark-fantasy trials drawn (none in the game).</summary>
    public static Trial Try;
    /// <summary>This garment in place of the one the seed draws, under <see cref="Trial.Garb"/>.</summary>
    public static Garb? Garb;
}
