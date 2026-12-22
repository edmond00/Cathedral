namespace Cathedral.Fight.Generators
{
    /// <summary>Organic-looking areas (forests, swamps, rocky terrain): the same density everywhere.</summary>
    public class NoisyGenerator : NoiseFieldGenerator
    {
        public float Density { get; set; } = 0.74f;

        public NoisyGenerator(CharMapping? mapping = null) : base(mapping) { }

        protected override float DensityAt(int x, int y) => Density;
    }
}
