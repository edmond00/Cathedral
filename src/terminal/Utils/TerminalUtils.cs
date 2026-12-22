using OpenTK.Mathematics;

namespace Cathedral.Terminal.Utils
{
    public enum TextAlignment
    {
        Left,
        Center,
        Right
    }

    public enum BoxStyle
    {
        None,
        Single,
        Double,
        Rounded,
        Thick
    }

    public static class BoxChars
    {
        public static class Single
        {
            public const char TopLeft = '┌';
            public const char TopRight = '┐';
            public const char BottomLeft = '└';
            public const char BottomRight = '┘';
            public const char Horizontal = '─';
            public const char Vertical = '│';
        }

        public static class Double
        {
            public const char TopLeft = '╔';
            public const char TopRight = '╗';
            public const char BottomLeft = '╚';
            public const char BottomRight = '╝';
            public const char Horizontal = '═';
            public const char Vertical = '║';
        }

        public static class Thick
        {
            public const char TopLeft = '┏';
            public const char TopRight = '┓';
            public const char BottomLeft = '┗';
            public const char BottomRight = '┛';
            public const char Horizontal = '━';
            public const char Vertical = '┃';
        }
    }

    /// <summary>
    /// Color constants referencing the centralized Config class.
    /// Maintained for backward compatibility with existing code.
    /// </summary>
    public static class Colors
    {
        public static readonly Vector4 Black = Config.Colors.Black;
        public static readonly Vector4 White = Config.Colors.White;
        public static readonly Vector4 DarkGray = Config.Colors.DarkGray;
        public static readonly Vector4 Transparent = Config.Colors.Transparent;
        
    }
}