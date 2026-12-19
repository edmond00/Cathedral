using System;
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;
using Cathedral.Terminal.Utils;

namespace Cathedral.Terminal
{
    /// <summary>
    /// Main terminal HUD class that coordinates all terminal components.
    /// Provides a high-level interface for terminal operations and handles rendering/input.
    /// </summary>
    public class TerminalHUD : IDisposable
    {
        private readonly TerminalView _view;
        private readonly GlyphAtlas _atlas;
        private readonly TerminalRenderer _renderer;
        private readonly TerminalInputHandler _inputHandler;
        
        private bool _visible = true;
        private float _opacity = 1.0f;
        private bool _disposed;
        private bool _transparentClickPassthrough;

        // Events for external interaction
        public event Action<int, int>? CellClicked;
        public event Action<int, int>? CellRightClicked;
        public event Action<int, int>? CellHovered;
        public event Action<int, int>? CellMouseReleased;
        public event System.Action? MouseLeft;

        public TerminalHUD(int width, int height, int cellSize = 32, int fontPixelSize = 24)
        {
            if (width <= 0 || height <= 0)
                throw new ArgumentException("Terminal dimensions must be positive");

            // Initialize components
            _view = new TerminalView(width, height);
            _atlas = new GlyphAtlas(cellSize, fontPixelSize);
            _renderer = new TerminalRenderer(_view, _atlas);
            _fine = new FineLayer(_view, _atlas);
            _inputHandler = new TerminalInputHandler(_view, _renderer);
            
            // Wire up events
            _inputHandler.CellClicked += OnCellClicked;
            _inputHandler.CellRightClicked += OnCellRightClicked;
            _inputHandler.CellHovered += OnCellHovered;
            _inputHandler.CellMouseReleased += OnCellMouseReleased;
            _inputHandler.MouseLeft += OnMouseLeft;
            
            Console.WriteLine($"Terminal: HUD initialized - {width}x{height} grid");
        }

        #region Properties

        /// <summary>
        /// Width of the terminal in characters
        /// </summary>
        public int Width => _view.Width;

        /// <summary>
        /// Height of the terminal in characters
        /// </summary>
        public int Height => _view.Height;

        /// <summary>
        /// Whether the terminal is visible and should be rendered
        /// </summary>
        public bool Visible
        {
            get => _visible;
            set => _visible = value;
        }

        /// <summary>
        /// Overall opacity of the terminal (0.0 = transparent, 1.0 = opaque)
        /// </summary>
        public float Opacity
        {
            get => _opacity;
            set => _opacity = Math.Clamp(value, 0.0f, 1.0f);
        }

        /// <summary>
        /// Access to the underlying view for advanced operations
        /// </summary>
        public TerminalView View => _view;

        /// <summary>
        /// Access to the glyph atlas for debugging or advanced use
        /// </summary>
        public GlyphAtlas Atlas => _atlas;

        /// <summary>
        /// Currently hovered cell coordinates
        /// </summary>
        public Vector2i? HoveredCell => _inputHandler.HoveredCell;
        
        /// <summary>
        /// Access to the input handler for coordinate conversion
        /// </summary>
        public TerminalInputHandler InputHandler => _inputHandler;

        #endregion

        #region Configuration

        /// <summary>
        /// Gets the character aspect ratio (height/width) from the font metrics.
        /// Used for aspect ratio correction when converting images to text.
        /// Returns 0 if calculation fails.
        /// </summary>
        public float GetCharacterAspectRatio()
        {
            return _atlas.GetCharacterAspectRatio();
        }

        #endregion

        #region Cell Operations

        /// <summary>
        /// Sets a single cell with character and colors
        /// </summary>
        public void SetCell(int x, int y, char character, Vector4 textColor, Vector4 backgroundColor)
        {
            _view.SetCell(x, y, character, textColor, backgroundColor);
        }

        private readonly FineLayer _fine;

        /// <summary>
        /// The half-cell grid drawn over this one, through the cells marked with
        /// <see cref="MarkFine"/>. See <see cref="FineLayer"/>.
        /// </summary>
        public FineLayer Fine => _fine;

        /// <summary>
        /// Lets the <see cref="Fine"/> layer show through main cell (x, y): its four half cells are
        /// drawn over it until anything is written to the cell. Write the cell's own glyph first
        /// (what <c>dump</c> reads there), then mark it.
        /// </summary>
        public void MarkFine(int x, int y)
        {
            if (_view.IsValidCoordinate(x, y)) _view[x, y].Fine = true;
        }

        /// <summary>
        /// Lets the <see cref="Fine"/> layer be drawn over main cell (x, y), the cell's own glyph
        /// still drawn under it (<see cref="TerminalCell.FineOver"/>). Write all four half cells,
        /// with a transparent ground wherever the cell should show through, then mark it.
        /// </summary>
        public void MarkFineOver(int x, int y)
        {
            if (_view.IsValidCoordinate(x, y)) _view[x, y].FineOver = true;
        }

        /// <summary>Whether main cell (x, y) still carries <see cref="MarkFineOver"/>'s mark.</summary>
        public bool IsFineOver(int x, int y) => _view.IsValidCoordinate(x, y) && _view[x, y].FineOver;

        /// <summary>
        /// Sets a cell with default colors
        /// </summary>
        public void SetCell(int x, int y, char character)
        {
            SetCell(x, y, character, Colors.White, Colors.Black);
        }

        /// <summary>
        /// Gets the character at the specified position
        /// </summary>
        public char GetCharacter(int x, int y)
        {
            return _view.GetCharacter(x, y);
        }

        /// <summary>
        /// Access to individual cells
        /// </summary>
        public TerminalCell this[int x, int y] => _view[x, y];

        #endregion

        #region Text Operations

        /// <summary>
        /// Renders text at the specified position
        /// </summary>
        public void Text(int x, int y, string text, Vector4 textColor, Vector4 backgroundColor, TextAlignment alignment = TextAlignment.Left)
        {
            _view.Text(x, y, text, textColor, backgroundColor, alignment);
        }

        /// <summary>
        /// Renders text with default colors
        /// </summary>
        public void Text(int x, int y, string text, TextAlignment alignment = TextAlignment.Left)
        {
            Text(x, y, text, Colors.White, Colors.Black, alignment);
        }

        /// <summary>
        /// Renders multiline text
        /// </summary>
        public void TextMultiline(int x, int y, string[] lines, Vector4 textColor, Vector4 backgroundColor, TextAlignment alignment = TextAlignment.Left)
        {
            _view.TextMultiline(x, y, lines, textColor, backgroundColor, alignment);
        }

        /// <summary>
        /// Renders multiline text with default colors
        /// </summary>
        public void TextMultiline(int x, int y, string[] lines, TextAlignment alignment = TextAlignment.Left)
        {
            TextMultiline(x, y, lines, Colors.White, Colors.Black, alignment);
        }

        #endregion

        #region Fill Operations

        /// <summary>
        /// Fills the entire terminal with the specified character and colors
        /// </summary>
        public void Fill(char character, Vector4 textColor, Vector4 backgroundColor)
        {
            _view.Fill(character, textColor, backgroundColor);
        }

        /// <summary>
        /// Fills a rectangular region
        /// </summary>
        public void FillRect(int x, int y, int width, int height, char character, Vector4 textColor, Vector4 backgroundColor)
        {
            _view.FillRect(x, y, width, height, character, textColor, backgroundColor);
        }

        /// <summary>
        /// Draws a grey vertical rule down the first and last column, edge to edge.
        ///
        /// Full-screen menus (main menu, settings, the protagonist submenus) sit over the
        /// 3D sphere, which stays visible to either side of them. Without an explicit edge
        /// the menu's black background and the skybox meet with nothing between them and
        /// the panel appears to bleed into the world. These rails give it a hard border.
        ///
        /// Call this <b>last</b>, after all content: it overwrites whatever occupied those
        /// two columns.
        /// </summary>
        public void DrawSideRails(Vector4 lineColor, Vector4 backgroundColor)
        {
            int lastCol = Width - 1;
            for (int y = 0; y < Height; y++)
            {
                SetCell(0, y, '│', lineColor, backgroundColor);
                SetCell(lastCol, y, '│', lineColor, backgroundColor);
            }
        }

        /// <summary>Draws the side rails in the standard grey on black.</summary>
        public void DrawSideRails()
            => DrawSideRails(Cathedral.Config.Colors.DarkGray20, Cathedral.Config.Colors.Black);

        /// <summary>
        /// Clears the entire terminal (fills with spaces)
        /// </summary>
        public void Clear()
        {
            _view.Clear();
        }

        /// <summary>
        /// Clears a rectangular region
        /// </summary>
        public void ClearRect(int x, int y, int width, int height)
        {
            _view.ClearRect(x, y, width, height);
        }

        /// <summary>
        /// Greys out a rectangular region: every visible foreground color is snapped to
        /// <paramref name="dimTextColor"/> and every visible background to <paramref name="dimBackgroundColor"/>.
        /// Characters are preserved. Snapping (rather than scaling) makes the operation idempotent,
        /// so it is safe to apply every frame over content that is not fully redrawn.
        /// Fully transparent cells are left untouched (WorldView passthrough).
        /// </summary>
        public void DimRect(int x, int y, int width, int height, Vector4 dimTextColor, Vector4 dimBackgroundColor)
        {
            int x0 = Math.Max(0, x), y0 = Math.Max(0, y);
            int x1 = Math.Min(Width, x + width), y1 = Math.Min(Height, y + height);
            for (int cy = y0; cy < y1; cy++)
            {
                for (int cx = x0; cx < x1; cx++)
                {
                    var cell = _view[cx, cy];
                    Vector4 fg = cell.TextColor.W < 0.01f ? cell.TextColor : dimTextColor;
                    Vector4 bg = cell.BackgroundColor.W < 0.01f ? cell.BackgroundColor : dimBackgroundColor;
                    cell.SetColors(fg, bg);
                }
            }
        }

        /// <summary>
        /// Darkens a rectangle in place: every cell keeps its glyph and its hue, text and ground
        /// alike multiplied by <paramref name="factor"/>. For a screen drawn in grounds as much as in
        /// glyphs — a map of coloured cards — which <see cref="DimRect"/> would flatten to black with
        /// a few grey letters left on it. Not idempotent: apply once to a frame freshly drawn.
        /// Fully transparent cells are left untouched.
        /// </summary>
        public void ShadeRect(int x, int y, int width, int height, float factor)
        {
            int x0 = Math.Max(0, x), y0 = Math.Max(0, y);
            int x1 = Math.Min(Width, x + width), y1 = Math.Min(Height, y + height);
            for (int cy = y0; cy < y1; cy++)
                for (int cx = x0; cx < x1; cx++)
                {
                    var cell = _view[cx, cy];
                    Vector4 fg = cell.TextColor, bg = cell.BackgroundColor;
                    if (fg.W >= 0.01f) fg = new Vector4(fg.X * factor, fg.Y * factor, fg.Z * factor, fg.W);
                    if (bg.W >= 0.01f) bg = new Vector4(bg.X * factor, bg.Y * factor, bg.Z * factor, bg.W);
                    cell.SetColors(fg, bg);
                }
        }

        #endregion

        #region Drawing Operations

        /// <summary>
        /// Draws a box outline
        /// </summary>
        public void DrawBox(int x, int y, int width, int height, BoxStyle style, Vector4 textColor, Vector4 backgroundColor)
        {
            _view.DrawBox(x, y, width, height, style, textColor, backgroundColor);
        }

        /// <summary>
        /// Draws a box with default colors
        /// </summary>
        public void DrawBox(int x, int y, int width, int height, BoxStyle style = BoxStyle.Single)
        {
            DrawBox(x, y, width, height, style, Colors.White, Colors.Black);
        }

        /// <summary>
        /// Draws a progress bar
        /// </summary>
        public void ProgressBar(int x, int y, int width, float percent, Vector4 fillColor, Vector4 emptyColor, Vector4 backgroundColor)
        {
            _view.ProgressBar(x, y, width, percent, fillColor, emptyColor, backgroundColor);
        }

        /// <summary>
        /// Draws a progress bar with default styling
        /// </summary>
        public void ProgressBar(int x, int y, int width, float percent)
        {
            _view.ProgressBar(x, y, width, percent);
        }

        #endregion

        #region Convenience Methods

        /// <summary>
        /// Writes text centered in the terminal
        /// </summary>
        public void CenteredText(int y, string text, Vector4 textColor, Vector4 backgroundColor)
        {
            Text(Width / 2, y, text, textColor, backgroundColor, TextAlignment.Center);
        }

        /// <summary>
        /// Writes text centered with default colors
        /// </summary>
        public void CenteredText(int y, string text)
        {
            CenteredText(y, text, Colors.White, Colors.Black);
        }

        /// <summary>
        /// Creates a simple message box
        /// </summary>
        public void MessageBox(string title, string[] content, BoxStyle style = BoxStyle.Single)
        {
            int maxWidth = Math.Max(title.Length + 4, content.Length > 0 ? content.Max(line => line?.Length ?? 0) + 4 : 6);
            int height = content.Length + 4;
            
            int x = (Width - maxWidth) / 2;
            int y = (Height - height) / 2;
            
            // Clear the area
            FillRect(x, y, maxWidth, height, ' ', Colors.White, Colors.Black);
            
            // Draw box
            DrawBox(x, y, maxWidth, height, style);
            
            // Draw title
            if (!string.IsNullOrEmpty(title))
            {
                Text(x + maxWidth / 2, y, $" {title} ", Colors.Yellow, Colors.Black, TextAlignment.Center);
            }
            
            // Draw content
            for (int i = 0; i < content.Length; i++)
            {
                Text(x + 2, y + 2 + i, content[i] ?? "", Colors.White, Colors.Black);
            }
        }

        /// <summary>
        /// Creates a simple input field display
        /// </summary>
        public void InputField(int x, int y, int width, string label, string value, bool focused = false)
        {
            // Draw label
            Text(x, y, label + ":", Colors.White, Colors.Black);
            
            // Draw input box
            Vector4 bgColor = focused ? Colors.DarkGray : Colors.Black;
            Vector4 textColor = focused ? Colors.White : Colors.LightGray;
            
            FillRect(x, y + 1, width, 1, ' ', textColor, bgColor);
            DrawBox(x, y + 1, width, 1, BoxStyle.Single, Colors.Gray, Colors.Black);
            
            // Draw value
            string displayValue = value ?? "";
            if (displayValue.Length > width - 2)
            {
                displayValue = displayValue.Substring(0, width - 2);
            }
            
            Text(x + 1, y + 1, displayValue, textColor, bgColor);
            
            // Draw cursor if focused
            if (focused && displayValue.Length < width - 2)
            {
                SetCell(x + 1 + displayValue.Length, y + 1, '_', Colors.White, bgColor);
            }
        }

        #endregion

        #region Rendering

        /// <summary>
        /// Renders the terminal to the screen
        /// </summary>
        public void Render(Vector2i windowSize)
        {
            if (!_visible || _disposed)
                return;
            
            // Create orthographic projection matrix for screen coordinates (top-left origin)
            Matrix4 projection = Matrix4.CreateOrthographicOffCenter(0, windowSize.X, windowSize.Y, 0, -1.0f, 1.0f);
            
            _renderer.Render(projection, windowSize);
            _fine.Render(windowSize);
        }

        /// <summary>
        /// Forces a complete refresh of the rendering
        /// </summary>
        public void ForceRefresh()
        {
            _renderer.ForceRefresh();
        }
        
        /// <summary>
        /// Sets the darken factor for the terminal (0.0 = black, 1.0 = normal).
        /// Used to dim the terminal when overlays are displayed.
        /// </summary>
        public void SetDarkenFactor(float factor)
        {
            _renderer.SetDarkenFactor(factor);
        }

        #endregion

        #region Input Handling

        /// <summary>
        /// Handles mouse movement events
        /// </summary>
        public void HandleMouseMove(Vector2 mousePosition, Vector2i windowSize)
        {
            if (!_visible) return;
            _inputHandler.HandleMouseMove(mousePosition, windowSize);
        }

        /// <summary>
        /// When enabled, clicks that land on a cell with a fully transparent background
        /// are not consumed by the terminal (they fall through to the 3D world below).
        /// Used in WorldView, where most of the terminal is empty.
        /// </summary>
        public bool TransparentClickPassthrough
        {
            get => _transparentClickPassthrough;
            set => _transparentClickPassthrough = value;
        }

        /// <summary>
        /// Returns true if the terminal logically owns the mouse at the given position
        /// (visible AND not a transparent passthrough cell). Used by the world hover
        /// detection so vertex hovers keep firing over transparent areas in WorldView.
        /// </summary>
        public bool ConsumesMouseAt(Vector2 mousePosition, Vector2i windowSize)
        {
            if (!_visible) return false;
            if (!_inputHandler.IsPositionInTerminal(mousePosition, windowSize)) return false;

            if (_transparentClickPassthrough)
            {
                var cell = _inputHandler.ScreenToCell(mousePosition, windowSize);
                if (cell.HasValue)
                {
                    var c = _view[cell.Value.X, cell.Value.Y];
                    bool transparent = c.BackgroundColor.W < 0.01f
                                       && (c.Character == ' ' || c.TextColor.W < 0.01f);
                    return !transparent;
                }
            }
            return true;
        }

        /// <summary>
        /// Handles mouse button down events
        /// Returns true if the terminal handled the event
        /// </summary>
        public bool HandleMouseDown(Vector2 mousePosition, Vector2i windowSize, MouseButton button)
        {
            if (!_visible) return false;

            // In passthrough mode, peek at the cell under the cursor and refuse to handle
            // clicks on transparent regions so they reach the world below.
            if (_transparentClickPassthrough)
            {
                var cell = _inputHandler.ScreenToCell(mousePosition, windowSize);
                if (cell.HasValue)
                {
                    var c = _view[cell.Value.X, cell.Value.Y];
                    bool transparent = c.BackgroundColor.W < 0.01f
                                       && (c.Character == ' ' || c.TextColor.W < 0.01f);
                    if (transparent) return false;
                }
            }

            return _inputHandler.HandleMouseDown(mousePosition, windowSize, button);
        }

        /// <summary>
        /// Handles mouse button up events
        /// </summary>
        public void HandleMouseUp(MouseButton button)
        {
            if (!_visible) return;
            _inputHandler.HandleMouseUp(button);
        }

        /// <summary>True while the left mouse button is held down (used for drag interactions).</summary>
        public bool IsLeftMouseDown => _inputHandler.IsLeftMouseDown;

        /// <summary>
        /// Checks if a screen position is within the terminal area
        /// </summary>
        public bool IsPositionInTerminal(Vector2 screenPosition, Vector2i windowSize)
        {
            return _visible && _inputHandler.IsPositionInTerminal(screenPosition, windowSize);
        }

        #endregion

        #region Event Handlers

        private void OnCellClicked(int x, int y)
        {
            CellClicked?.Invoke(x, y);
        }

        private void OnCellRightClicked(int x, int y)
        {
            CellRightClicked?.Invoke(x, y);
        }

        private void OnCellHovered(int x, int y)
        {
            CellHovered?.Invoke(x, y);
        }

        private void OnCellMouseReleased(int x, int y)
        {
            CellMouseReleased?.Invoke(x, y);
        }

        private void OnMouseLeft()
        {
            MouseLeft?.Invoke();
        }

        #endregion

        #region Debug and Utility

        /// <summary>
        /// Gets layout information for debugging
        /// </summary>
        public TerminalLayoutInfo GetLayoutInfo(Vector2i windowSize)
        {
            return _inputHandler.GetLayoutInfo(windowSize);
        }

        /// <summary>
        /// Gets atlas information for debugging
        /// </summary>
        public string GetAtlasInfo()
        {
            return _atlas.GetAtlasInfo();
        }

        /// <summary>
        /// Gets detailed terminal state information
        /// </summary>
        public string GetDebugInfo(Vector2i windowSize)
        {
            var layout = GetLayoutInfo(windowSize);
            var atlas = GetAtlasInfo();
            var dirtyCells = _view.GetDirtyCellCount();
            
            return $"Terminal Debug Info:\n" +
                   $"Grid: {Width}x{Height}\n" +
                   $"Visible: {_visible}, Opacity: {_opacity:F2}\n" +
                   $"Dirty Cells: {dirtyCells}\n" +
                   $"Hovered: {HoveredCell}\n" +
                   $"{layout}\n" +
                   $"{atlas}";
        }

        #endregion

        #region Disposal

        public void Dispose()
        {
            if (!_disposed)
            {
                // Unwire events
                _inputHandler.CellClicked -= OnCellClicked;
                _inputHandler.CellRightClicked -= OnCellRightClicked;
                _inputHandler.CellHovered -= OnCellHovered;
                _inputHandler.MouseLeft -= OnMouseLeft;
                
                // Dispose components
                _renderer?.Dispose();
                _fine?.Dispose();
                _atlas?.Dispose();
                
                _disposed = true;
                Console.WriteLine("Terminal: HUD disposed");
            }
        }

        #endregion
    }

    // Extension methods for common operations
    public static class TerminalExtensions
    {
        /// <summary>
        /// Extension to find the maximum length in a string array
        /// </summary>
        public static int Max(this string[] strings, Func<string, int> selector)
        {
            int max = 0;
            foreach (var str in strings)
            {
                int value = selector(str);
                if (value > max) max = value;
            }
            return max;
        }
    }
}