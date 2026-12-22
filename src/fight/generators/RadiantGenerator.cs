namespace Cathedral.Fight.Generators
{
    /// <summary>
    /// Noise map where the wall-density threshold rises with distance from the map centre.
    /// The result is an open arena in the middle that grows denser and more impassable
    /// toward the edges, like a clearing surrounded by thick forest or ruins.
    /// </summary>
    public class RadiantGenerator : NoiseFieldGenerator
    {
        /// <summary>Threshold at the exact centre of the map (fewest walls).</summary>
        public float CentreDensity { get; set; } = 0.88f;

        /// <summary>Threshold at the furthest corner of the map (most walls).</summary>
        public float EdgeDensity   { get; set; } = 0.40f;

        /// <summary>How fast the transition happens: 1 is linear, more is a slow centre and fast edges, less the inverse.</summary>
        public float FalloffPower  { get; set; } = 1.6f;

        public RadiantGenerator(CharMapping? mapping = null) : base(mapping) { }

        protected override float DensityAt(int x, int y)
        {
            float cx = (FightArea.Width  - 1) * 0.5f;
            float cy = (FightArea.Height - 1) * 0.5f;
            float dx = x - cx, dy = y - cy;
            float distance = MathF.Sqrt(dx * dx + dy * dy) / MathF.Sqrt(cx * cx + cy * cy); // 0 at the centre, 1 at a corner
            return Math.Clamp(
                CentreDensity + (EdgeDensity - CentreDensity) * MathF.Pow(distance, FalloffPower),
                0.05f, 0.95f);
        }
    }
}
