// MapGround.cs — the old map under the narration's thought trees: a sparse texture of the ground
// round every card the party has stood in, drawn in half cells and fading out from the card.
using System;
using System.Linq;
using OpenTK.Mathematics;
using Cathedral.Game.Narrative;
using Cathedral.Game.Scene;

namespace Cathedral.Game;

/// <summary>
/// What the ground round a visited card is drawn with: a few marks of the kind of place it is,
/// furrows for a field, ripples for a shore, crowns for a wood, chosen by the area's <b>type</b>
/// (through the <see cref="Places"/> groups, never by a name). Nothing where nobody has been.
///
/// <para>It is the map's middle plane of light: brighter than the ground it stands on, darker than
/// any road, and much darker than the ink of the trees drawn over it, which clear it under them.</para>
/// </summary>
public static class MapGround
{
    /// <summary>
    /// The motifs of one kind of ground — each a few rows of half-cell marks, a space being no mark
    /// — the hue they are drawn in, and how thickly they are set round the card.
    /// </summary>
    public sealed record Texture(string[][] Motifs, Hue Hue, float Density);

    /// <summary>The game's three hues: grey for nature, gold for what is worked and built, purple for water and the underground.</summary>
    public enum Hue { Grey, Gold, Purple }

    private static Texture T(Hue hue, float density, params string[] motifs)
        => new(motifs.Select(m => m.Split('/')).ToArray(), hue, density);

    // A clump of crowns; a parcel of furrows; a reach of waves; a range of peaks. What an old map
    // draws a place's ground with, so the eye reads it as a kind of country and not as dust.
    private static readonly Texture Wood    = T(Hue.Grey, 0.95f, "♣♠/ ♣", "♠♣♣", " ♠/♣♠");
    private static readonly Texture Grass   = T(Hue.Grey, 0.80f, "\" \"", "\",", " ,/\"");
    private static readonly Texture Field   = T(Hue.Gold, 0.90f, "===/===", "====", "---/---");
    private static readonly Texture Wet     = T(Hue.Purple, 0.80f, "~,~", ",~", "~ ,");
    private static readonly Texture Water   = T(Hue.Purple, 0.90f, "~≈~", "≈~/ ~≈", "~~");
    private static readonly Texture Rock    = T(Hue.Grey, 0.80f, " ^/∧∧", "∧^∧", "^∧");
    private static readonly Texture Sand    = T(Hue.Gold, 0.75f, ". :", ":.", " ·/. ");
    private static readonly Texture Ice     = T(Hue.Grey, 0.70f, "* ·", "·*", "*");
    private static readonly Texture Cave    = T(Hue.Purple, 0.70f, "∘ ·", "·∘", "∘");
    private static readonly Texture Ruin    = T(Hue.Grey, 0.70f, "▚ ▚", "·▚", "▚");
    private static readonly Texture Street  = T(Hue.Gold, 0.75f, "∘∘∘", "∘ ∘/ ∘", "∘∘");
    private static readonly Texture Indoors = T(Hue.Purple, 0.65f, "· ·", "·", "·  ·");
    private static readonly Texture Open    = T(Hue.Grey, 0.75f, "\" ,", "'\"", "\"");

    /// <summary>The texture of <paramref name="area"/>'s ground, by what kind of area it is.</summary>
    public static Texture For(Area area, bool interior)
    {
        var t = area.GetType();
        bool In(Type[] group) => group.Contains(t);
        if (In(Places.Woodland)) return Wood;
        if (In(Places.FreshWater) || In(Places.Shore)) return Water;
        if (In(Places.Damp)) return Wet;
        if (In(Places.Fields) || In(Places.Stock)) return Field;
        if (In(Places.Grassland) || In(Places.Wilds)) return Grass;
        if (In(Places.Heights)) return Rock;
        if (In(Places.Desert)) return Sand;
        if (In(Places.Ice)) return Ice;
        if (In(Places.Underground) || In(Places.MushroomCellar)) return Cave;
        if (In(Places.Ruins) || In(Places.Graves)) return Ruin;
        if (In(Places.Streets)) return Street;
        return interior ? Indoors : Open;
    }

    /// <summary>A mark's ink at a strength of 0 (barely there) to 1 (beside its card).</summary>
    public static Vector4 Ink(Hue hue, float strength)
    {
        float l = 0.18f + 0.24f * strength;
        return hue switch
        {
            Hue.Gold   => new Vector4(l * 1.10f, l * 0.98f, l * 0.62f, 1f),
            Hue.Purple => new Vector4(l * 0.95f, l * 0.70f, l * 1.15f, 1f),
            _          => new Vector4(l, l, l * 0.97f, 1f),
        };
    }

    /// <summary>A hash of a half cell and a salt, in [0, 1): the same place draws the same marks.</summary>
    public static float Hash(int x, int y, int salt)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393) + (uint)(y * 668265263) + (uint)(salt * 2147483647);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xffffff) / 16777216f;
        }
    }

    /// <summary>Smooth value noise in [0, 1): patches of more and of fewer marks.</summary>
    public static float Noise(float x, float y, int salt)
    {
        int x0 = (int)MathF.Floor(x), y0 = (int)MathF.Floor(y);
        float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        float a = Hash(x0, y0, salt), b = Hash(x0 + 1, y0, salt);
        float c = Hash(x0, y0 + 1, salt), d = Hash(x0 + 1, y0 + 1, salt);
        return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
    }
}
