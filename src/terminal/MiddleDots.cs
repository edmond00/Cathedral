namespace Cathedral.Terminal
{
    /// <summary>
    /// A 2x2 pixel image in one glyph, which the map's vignettes are written in: fifteen characters
    /// of the Private Use Area (U+E101..U+E10F, the low four bits the quarters set), which the atlas
    /// draws itself (<see cref="GlyphAtlas"/>) as four round dots, one centred in each quarter
    /// (<see cref="Diameter"/> keeps them apart).
    ///
    /// They were once the braille characters made only of a cell's four middle dots (2, 3, 5, 6),
    /// and the atlas drew those fifteen as discs wherever they appeared: a loading spinner passing
    /// through ⠴ and ⠦ swelled to twice its size for two frames. A code point of their own keeps
    /// braille the font's everywhere. <see cref="Printable"/> turns them back into that braille for
    /// text output (the CLI's <c>dump</c>), where it reads as the same picture.
    /// </summary>
    public static class MiddleDots
    {
        private const char First = '\uE100';

        // Quarter q of the cell (0 top left, 1 top right, 2 bottom left, 3 bottom right) is this braille dot.
        private static readonly int[] BrailleDot = { 0x02, 0x10, 0x04, 0x20 };

        /// <summary>A dot's diameter, and where the centres of the near and far dots stand, in cells.</summary>
        /// <remarks>
        /// The quad is drawn <c>GlyphScale</c> (1.2 by default) times its cell, so the dots stand
        /// half a cell apart on screen. The diameter keeps a clear gap between them: at 0.38 they
        /// touched and a vignette read as a blurred image, not as text; at 0.26 each dot stays a dot.
        /// </remarks>
        public const float Diameter = 0.26f, Near = 0.28f, Far = 0.72f;

        /// <summary>The glyph whose dots are the quarters set in <paramref name="quarters"/> (bit q for quarter q); a space for none.</summary>
        public static char Of(int quarters)
        {
            quarters &= 0xF;
            return quarters == 0 ? ' ' : (char)(First + quarters);
        }

        /// <summary>Whether <paramref name="ch"/> is one of the fifteen.</summary>
        public static bool IsDots(char ch) => ch > First && ch <= First + 0xF;

        /// <summary>The quarters a glyph of the fifteen sets, bit q for quarter q.</summary>
        public static int BitsOf(char ch) => IsDots(ch) ? ch - First : 0;

        /// <summary>The character to print for <paramref name="ch"/> as text: the braille of the same middle dots for one of the fifteen, itself otherwise.</summary>
        public static char Printable(char ch)
        {
            if (!IsDots(ch)) return ch;
            int quarters = BitsOf(ch), bits = 0;
            for (int q = 0; q < 4; q++)
                if ((quarters >> q & 1) != 0) bits |= BrailleDot[q];
            return (char)(0x2800 + bits);
        }
    }
}
