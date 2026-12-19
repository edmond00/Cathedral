#nullable disable
namespace Cathedral.Game.PortraitArt;

/// <summary>Speed levers, both on in the game; the bench ran with them off to check the prototype's arithmetic.</summary>
static class Opt
{
    /// <summary>Value noise hashed with integer arithmetic in place of fract(sin(x) * 43758): the same kind of noise,
    /// a different draw, so textures change in detail but not in character.</summary>
    public static bool FastHash = true;
    /// <summary>Costly parts (hair, beard, brows, hood, veil, the cloth's folds, the arms' wool) answer with a cheap lower
    /// bound when they are farther than <see cref="Margin"/>: the march takes the same path near the surface, and the
    /// shadows and occlusion, which never read a distance beyond it, are unchanged.</summary>
    public static bool Bounds = true;
    public const float Margin = 0.4f;
}
