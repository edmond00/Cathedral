using System;
using OpenTK.Mathematics;
using Cathedral.Terminal.Utils;

namespace Cathedral.Terminal
{
    /// <summary>
    /// Manages the terminal grid and provides high-level operations for text rendering.
    /// Similar to the original TerminalView but optimized for OpenGL rendering.
    /// </summary>
    public class TerminalView
    {
        private readonly TerminalCell[,] _cells;
        private readonly int _width;
        private readonly int _height;
        private bool _hasChanges;

        public TerminalView(int width, int height)
        {
            if (width <= 0 || height <= 0)
                throw new ArgumentException("Terminal dimensions must be positive");

            _width = width;
            _height = height;
            _cells = new TerminalCell[height, width];
            _hasChanges = false;

            // Initialize all cells
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    _cells[y, x] = new TerminalCell();
                }
            }
        }

        #region Properties

        public int Width => _width;
        public int Height => _height;
        public bool HasChanges => _hasChanges;

        /// <summary>
        /// Indexer to access cells by coordinates
        /// </summary>
        public TerminalCell this[int x, int y]
        {
            get
            {
                if (!IsValidCoordinate(x, y))
                    throw new ArgumentOutOfRangeException($"Coordinate ({x},{y}) is out of bounds for {_width}x{_height} terminal");
                return _cells[y, x];
            }
        }

        #endregion

        #region Coordinate Validation

        public bool IsValidCoordinate(int x, int y)
        {
            return x >= 0 && x < _width && y >= 0 && y < _height;
        }

        #endregion

        #region Basic Cell Operations

        /// <summary>
        /// Sets a single cell with character and colors
        /// </summary>
        public void SetCell(int x, int y, char character, Vector4 textColor, Vector4 backgroundColor)
        {
            if (!IsValidCoordinate(x, y)) return;
            
            _cells[y, x].Set(character, textColor, backgroundColor);
            _hasChanges = true;
        }

        #endregion

        #region Fill Operations

        /// <summary>
        /// Fills the entire terminal with the specified character and colors
        /// </summary>
        public void Fill(char character, Vector4 textColor, Vector4 backgroundColor)
        {
            for (int y = 0; y < _height; y++)
            {
                for (int x = 0; x < _width; x++)
                {
                    _cells[y, x].Set(character, textColor, backgroundColor);
                }
            }
            _hasChanges = true;
        }

        /// <summary>
        /// Fills a rectangular region
        /// </summary>
        public void FillRect(int x, int y, int width, int height, char character, Vector4 textColor, Vector4 backgroundColor)
        {
            for (int dy = 0; dy < height; dy++)
            {
                for (int dx = 0; dx < width; dx++)
                {
                    int cellX = x + dx;
                    int cellY = y + dy;
                    if (IsValidCoordinate(cellX, cellY))
                    {
                        _cells[cellY, cellX].Set(character, textColor, backgroundColor);
                    }
                }
            }
            _hasChanges = true;
        }

        /// <summary>
        /// Clears the entire terminal (fills with spaces and default colors)
        /// </summary>
        public void Clear()
        {
            Fill(' ', Colors.White, Colors.Black);
        }

        #endregion

        #region Text Operations

        /// <summary>
        /// Renders text at the specified position with alignment
        /// </summary>
        public void Text(int x, int y, string text, Vector4 textColor, Vector4 backgroundColor, TextAlignment align = TextAlignment.Left)
        {
            if (string.IsNullOrEmpty(text)) return;

            // Calculate starting position based on alignment
            int startX = x;
            switch (align)
            {
                case TextAlignment.Center:
                    startX = x - text.Length / 2;
                    break;
                case TextAlignment.Right:
                    startX = x - text.Length;
                    break;
            }

            // Render each character
            for (int i = 0; i < text.Length; i++)
            {
                int cellX = startX + i;
                if (IsValidCoordinate(cellX, y))
                {
                    _cells[y, cellX].Set(text[i], textColor, backgroundColor);
                }
            }
            _hasChanges = true;
        }

        #endregion

        #region Box Drawing

        /// <summary>
        /// Draws a box outline using box drawing characters
        /// </summary>
        public void DrawBox(int x, int y, int width, int height, BoxStyle style, Vector4 textColor, Vector4 backgroundColor)
        {
            if (width < 2 || height < 2) return;

            char topLeft, topRight, bottomLeft, bottomRight;
            char horizontal, vertical;

            // Select characters based on style
            switch (style)
            {
                case BoxStyle.Single:
                    topLeft = BoxChars.Single.TopLeft;
                    topRight = BoxChars.Single.TopRight;
                    bottomLeft = BoxChars.Single.BottomLeft;
                    bottomRight = BoxChars.Single.BottomRight;
                    horizontal = BoxChars.Single.Horizontal;
                    vertical = BoxChars.Single.Vertical;
                    break;
                case BoxStyle.Double:
                    topLeft = BoxChars.Double.TopLeft;
                    topRight = BoxChars.Double.TopRight;
                    bottomLeft = BoxChars.Double.BottomLeft;
                    bottomRight = BoxChars.Double.BottomRight;
                    horizontal = BoxChars.Double.Horizontal;
                    vertical = BoxChars.Double.Vertical;
                    break;
                case BoxStyle.Thick:
                    topLeft = BoxChars.Thick.TopLeft;
                    topRight = BoxChars.Thick.TopRight;
                    bottomLeft = BoxChars.Thick.BottomLeft;
                    bottomRight = BoxChars.Thick.BottomRight;
                    horizontal = BoxChars.Thick.Horizontal;
                    vertical = BoxChars.Thick.Vertical;
                    break;
                default:
                    return; // No box for None style
            }

            // Draw corners
            SetCell(x, y, topLeft, textColor, backgroundColor);
            SetCell(x + width - 1, y, topRight, textColor, backgroundColor);
            SetCell(x, y + height - 1, bottomLeft, textColor, backgroundColor);
            SetCell(x + width - 1, y + height - 1, bottomRight, textColor, backgroundColor);

            // Draw horizontal lines
            for (int i = 1; i < width - 1; i++)
            {
                SetCell(x + i, y, horizontal, textColor, backgroundColor);
                SetCell(x + i, y + height - 1, horizontal, textColor, backgroundColor);
            }

            // Draw vertical lines
            for (int i = 1; i < height - 1; i++)
            {
                SetCell(x, y + i, vertical, textColor, backgroundColor);
                SetCell(x + width - 1, y + i, vertical, textColor, backgroundColor);
            }
        }

        #endregion

        #region Progress Bar

        #endregion

        #region Dirty State Management

        /// <summary>
        /// Marks all cells as clean (called after successful render)
        /// </summary>
        internal void MarkAllClean()
        {
            for (int y = 0; y < _height; y++)
            {
                for (int x = 0; x < _width; x++)
                {
                    _cells[y, x].MarkClean();
                }
            }
            _hasChanges = false;
        }

        /// <summary>
        /// Forces all cells to be marked as dirty
        /// </summary>
        public void MarkAllDirty()
        {
            for (int y = 0; y < _height; y++)
            {
                for (int x = 0; x < _width; x++)
                {
                    _cells[y, x].MarkDirty();
                }
            }
            _hasChanges = true;
        }

        #endregion

        #region Enumeration

        /// <summary>
        /// Enumerates all cells with their coordinates
        /// </summary>
        public System.Collections.Generic.IEnumerable<(int x, int y, TerminalCell cell)> EnumerateCells()
        {
            for (int y = 0; y < _height; y++)
            {
                for (int x = 0; x < _width; x++)
                {
                    yield return (x, y, _cells[y, x]);
                }
            }
        }

        #endregion
    }
}