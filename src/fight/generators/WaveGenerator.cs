namespace Cathedral.Fight.Generators
{
    /// <summary>
    /// Organic noise map where the wall-density threshold oscillates vertically like a
    /// sine wave.  This creates alternating horizontal bands of dense walls and open
    /// space, giving the feel of terrain layers (ridges, valleys, corridors between cliffs).
    /// </summary>
    public class WaveGenerator : NoiseFieldGenerator
    {
        /// <summary>Mid-point noise threshold (cells above it = wall at the flat parts of the wave).</summary>
        public float BaseDensity  { get; set; } = 0.72f;

        /// <summary>How far the threshold swings above/below BaseDensity (0 = flat = same as NoisyGenerator).</summary>
        public float Amplitude    { get; set; } = 0.26f;

        /// <summary>Number of full sine cycles from top to bottom of the map.</summary>
        public float WaveFreq     { get; set; } = 2.5f;

        /// <summary>Phase offset (radians).</summary>
        public float PhaseOffset  { get; set; } = 0f;

        public WaveGenerator(CharMapping? mapping = null) : base(mapping) { }

        protected override float DensityAt(int x, int y)
            => Math.Clamp(
                BaseDensity + Amplitude * MathF.Sin((2f * MathF.PI * WaveFreq * y / FightArea.Height) + PhaseOffset),
                0.05f, 0.95f);
    }
}
