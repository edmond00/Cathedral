namespace Cathedral.Terminal
{
    /// <summary>
    /// The fifteen braille characters made only of a cell's four middle dots (dots 2, 3, 5 and 6):
    /// a 2x2 pixel image in one glyph, which the map's vignettes are written in. The atlas draws
    /// them itself (<see cref="GlyphAtlas"/>) as four round dots, one centred in
    /// each quarter: the fonts' own sit high and fill a third of it, too small to be read as a
    /// picture at the size of a card.
    /// </summary>
    public static class MiddleDots
    {
        // Quarter q of the cell (0 top left, 1 top right, 2 bottom left, 3 bottom right) is this dot.
        private static readonly int[] Dot = { 0x02, 0x10, 0x04, 0x20 };
        private const int AnyMiddle = 0x02 | 0x10 | 0x04 | 0x20;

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
            int bits = 0;
            for (int q = 0; q < 4; q++)
                if ((quarters >> q & 1) != 0) bits |= Dot[q];
            return bits == 0 ? ' ' : (char)(0x2800 + bits);
        }

        /// <summary>Whether <paramref name="ch"/> is one of the fifteen.</summary>
        public static bool IsDots(char ch)
        {
            int b = ch - 0x2800;
            return b > 0 && b < 256 && (b & ~AnyMiddle) == 0;
        }

        /// <summary>The quarters a glyph of the fifteen sets, bit q for quarter q.</summary>
        public static int BitsOf(char ch)
        {
            int b = ch - 0x2800, quarters = 0;
            for (int q = 0; q < 4; q++)
                if ((b & Dot[q]) != 0) quarters |= 1 << q;
            return quarters;
        }
    }
}
