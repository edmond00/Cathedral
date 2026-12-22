using Cathedral.Glyph;

namespace Cathedral.Fight.Generators
{
    /// <summary>
    /// Ground cut out of a Perlin noise field: a cell whose noise is above <see cref="DensityAt"/> is
    /// a wall, and the passable band below it is split into dangerous, treacherous, soft and free ground.
    /// </summary>
    public abstract class NoiseFieldGenerator : FightAreaGeneratorBase
    {
        /// <summary>Spatial frequency of the noise field.</summary>
        public float NoiseScale { get; set; } = 0.12f;

        // Shares of the passable band; the rest is free.
        public float DangerousFraction   { get; set; } = 0.016f; // ~1% of total cells
        public float TreacherousFraction { get; set; } = 0.12f;
        public float SoftFraction        { get; set; } = 0.20f;

        protected NoiseFieldGenerator(CharMapping? mapping) : base(mapping) { }

        /// <summary>The noise, 0..1, above which the cell at (x, y) is a wall: higher is fewer walls.</summary>
        protected abstract float DensityAt(int x, int y);

        protected override void GenerateInternal(FightArea area)
        {
            // Keep the offset in [0,100] so float precision is maintained for every cell: a large seed
            // multiplied by a big constant would overflow the mantissa and make every cell sample the
            // same noise point.
            var seedRng = new Random(Seed);
            float offX = (float)seedRng.NextDouble() * 100f;
            float offY = (float)seedRng.NextDouble() * 100f;

            float[,] noise = new float[FightArea.Width, FightArea.Height];
            float min = float.MaxValue, max = float.MinValue;
            for (int y = 0; y < FightArea.Height; y++)
            for (int x = 0; x < FightArea.Width; x++)
            {
                float n = Perlin.Fbm((x * NoiseScale) + offX, (y * NoiseScale) + offY, 4);
                noise[x, y] = n;
                min = Math.Min(min, n);
                max = Math.Max(max, n);
            }

            float range = Math.Max(0.001f, max - min);

            for (int y = 0; y < FightArea.Height; y++)
            for (int x = 0; x < FightArea.Width; x++)
            {
                float t = (noise[x, y] - min) / range;
                float density = DensityAt(x, y);

                TerrainType type;
                if (t >= density)
                {
                    // Never wall off the spawn zones or the cells beside the exit.
                    bool isProtected = FightArea.IsInReservedZone(x, y) ||
                                       (Math.Abs(x - FightArea.ExitCol) <= 2 &&
                                        Math.Abs(y - FightArea.ExitRow) <= 2);
                    type = isProtected ? TerrainType.FreeSpace : TerrainType.HardObstacle;
                }
                else
                {
                    float passable = t / density;
                    if      (passable < DangerousFraction)                                      type = TerrainType.DangerousTerrain;
                    else if (passable < DangerousFraction + TreacherousFraction)                type = TerrainType.TreacherousTerrain;
                    else if (passable < DangerousFraction + TreacherousFraction + SoftFraction) type = TerrainType.SoftObstacle;
                    else                                                                        type = TerrainType.FreeSpace;
                }

                area.SetTerrain(x, y, type, Mapping, Rng);
            }
        }
    }
}
