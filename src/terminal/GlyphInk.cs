using System;
using System.Collections.Generic;
using System.IO;
using SixLabors.Fonts;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using Font = SixLabors.Fonts.Font;

namespace Cathedral.Terminal
{
    /// <summary>
    /// How much of each quarter of its cell a glyph inks, 0 to 1, as the atlas draws it: the main
    /// font or the fallback, centred, at the atlas's proportions. What turns a picture drawn in
    /// glyphs back into an image of light, to be read at another size (the map's vignettes are a
    /// scene's picture brought down to a card). Rasterised once a character, on the CPU, and kept.
    /// </summary>
    public static class GlyphInk
    {
        private const int Cell = 32, FontSize = 24;
        private static readonly Dictionary<char, float[]> Kept = new();
        private static readonly object Lock = new();
        private static Font? _main, _fallback;
        private static bool _loaded;

        /// <summary>The ink of <paramref name="glyph"/> in quarters 0 top left, 1 top right, 2 bottom left, 3 bottom right.</summary>
        public static float[] Quarters(char glyph)
        {
            lock (Lock)
            {
                if (Kept.TryGetValue(glyph, out var kept)) return kept;
                var q = Measure(glyph);
                Kept[glyph] = q;
                return q;
            }
        }

        private static float[] Measure(char glyph)
        {
            var q = new float[4];
            if (glyph == ' ' || !GlyphFonts.IsDrawable(glyph)) return q;
            if (MiddleDots.IsDots(glyph))
            {
                // Each dot is a disc of the given diameter in its quarter.
                float share = MathF.PI * MiddleDots.Diameter * MiddleDots.Diameter / 4f / 0.25f;
                int bits = MiddleDots.BitsOf(glyph);
                for (int i = 0; i < 4; i++) q[i] = (bits >> i & 1) != 0 ? share : 0f;
                return q;
            }
            Load();
            if (_main == null) return q;
            try
            {
                var font = GlyphFonts.Choose(glyph, _main, _fallback);
                using var image = new Image<L8>(Cell, Cell);
                var options = new RichTextOptions(font)
                {
                    Origin = new PointF(Cell / 2f, Cell / 2f),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                };
                float stroke = font.Size * Config.Terminal.GlyphStrokeFactor;
                image.Mutate(ctx =>
                {
                    if (stroke > 0f) ctx.DrawText(options, glyph.ToString(), Brushes.Solid(Color.White), Pens.Solid(Color.White, stroke));
                    else ctx.DrawText(options, glyph.ToString(), Color.White);
                });
                const int half = Cell / 2;
                for (int y = 0; y < Cell; y++)
                    for (int x = 0; x < Cell; x++)
                        q[(y >= half ? 2 : 0) + (x >= half ? 1 : 0)] += image[x, y].PackedValue / 255f;
                for (int i = 0; i < 4; i++) q[i] = Math.Min(1f, q[i] / (half * half));
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[glyph-ink] U+{(int)glyph:X4}: {ex.Message}");
            }
            return q;
        }

        private static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            try
            {
                var fonts = new FontCollection();
                if (File.Exists(Config.Terminal.FontPath))
                    _main = fonts.Add(Config.Terminal.FontPath).CreateFont(FontSize, FontStyle.Regular);
                if (File.Exists(Config.Terminal.FallbackFontPath))
                    _fallback = fonts.Add(Config.Terminal.FallbackFontPath).CreateFont(FontSize, FontStyle.Regular);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[glyph-ink] fonts: {ex.Message}");
            }
        }
    }
}
