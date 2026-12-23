using System;
using System.Collections.Generic;
using System.IO;
using SixLabors.Fonts;
using Font = SixLabors.Fonts.Font;   // keep explicit alias: System.Drawing.Font may still be present via transitive references
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using SixLabors.ImageSharp.Drawing.Processing;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace Cathedral.Terminal
{
    /// <summary>
    /// Information about a glyph in the texture atlas
    /// </summary>
    public struct GlyphInfo
    {
        public char Glyph;
        public float UvX, UvY, UvW, UvH;
        
        public Vector4 UvRect => new Vector4(UvX, UvY, UvW, UvH);
        
        public GlyphInfo(char glyph, float uvX, float uvY, float uvW, float uvH)
        {
            Glyph = glyph;
            UvX = uvX;
            UvY = uvY;
            UvW = uvW;
            UvH = uvH;
        }
    }

    /// <summary>
    /// Manages font texture atlas generation for terminal rendering.
    /// Reuses patterns from GlyphSphereCore but optimized for terminal use.
    /// </summary>
    public class GlyphAtlas : IDisposable
    {
        private readonly Dictionary<char, GlyphInfo> _glyphMap;
        private readonly int _cellSize;
        private readonly int _fontPixelSize;
        private string _currentGlyphSet;
        private int _textureId;
        private Font? _font;
        private Font? _fallbackFont;
        private bool _disposed;

        // Default terminal glyph set (ASCII printable characters)
        private const string DEFAULT_GLYPH_SET = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~";
        
        // Transparent gutter between glyphs, in atlas texels. Scaled with the raster like every
        // other size here — see Config.Terminal.GlyphAtlasPadding for why a mip chain needs more
        // of it than a plain bilinear sample does.
        private static int GlyphPadding =>
            Config.Terminal.GlyphAtlasPadding * Config.Terminal.AtlasSupersample;

        /// <param name="cellSize">Cell size in <i>cell units</i>, not atlas texels.</param>
        /// <param name="fontPixelSize">Font size in cell units, likewise.</param>
        public GlyphAtlas(int cellSize = 64, int fontPixelSize = 48)
        {
            // The supersample is applied here and nowhere else, so every caller keeps passing the
            // on-screen cell size it already thinks in and no UV, quad or layout downstream moves:
            // the UV rect is normalized against the atlas it is measured in. See
            // Config.Terminal.AtlasSupersample.
            _cellSize = cellSize * Config.Terminal.AtlasSupersample;
            _fontPixelSize = fontPixelSize * Config.Terminal.AtlasSupersample;
            _glyphMap = new Dictionary<char, GlyphInfo>();
            _currentGlyphSet = "";
            _textureId = 0;
            
            LoadFont();
            BuildAtlas(DEFAULT_GLYPH_SET);
        }

        #region Properties

        public int TextureId => _textureId;
        public int CellSize => _cellSize;
        public int FontPixelSize => _fontPixelSize;
        public string CurrentGlyphSet => _currentGlyphSet;
        public int GlyphCount => _glyphMap.Count;

        /// <summary>
        /// Bumped on every rebuild. <b>A rebuild invalidates every UV this atlas has ever handed
        /// out</b> — the grid is re-laid-out from scratch (its column count is the square root of
        /// the glyph count), so adding one glyph moves all the others. Anything that caches a
        /// <see cref="GlyphInfo"/> beyond the call — both terminal renderers cache one per cell in
        /// a GPU instance buffer — must compare this against the version it built with and rebuild
        /// when they differ. Without that the cached UVs point into the new layout at the old
        /// coordinates, which draws the wrong characters until something unrelated dirties the
        /// buffer.
        /// </summary>
        public int Version { get; private set; }

        #endregion

        #region Font Management

        private void LoadFont()
        {
            var fontCollection = new FontCollection();
            
            // Load main font
            try
            {
                string fontPath = Config.Terminal.FontPath;
                
                if (File.Exists(fontPath))
                {
                    var fontFamily = fontCollection.Add(fontPath);
                    _font = fontFamily.CreateFont(_fontPixelSize, FontStyle.Regular);
                    Console.WriteLine($"Terminal: Loaded main font from {fontPath}");
                }
                else
                {
                    throw new FileNotFoundException($"Font not found: {fontPath}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Terminal: Failed to load main font, falling back to system font: {ex.Message}");
                try
                {
                    _font = SystemFonts.CreateFont("Consolas", _fontPixelSize, FontStyle.Regular);
                }
                catch
                {
                    _font = SystemFonts.CreateFont("Courier New", _fontPixelSize, FontStyle.Regular);
                }
            }
            
            // Load fallback font
            try
            {
                string fallbackFontPath = Config.Terminal.FallbackFontPath;
                
                if (File.Exists(fallbackFontPath))
                {
                    var fallbackFontFamily = fontCollection.Add(fallbackFontPath);
                    _fallbackFont = fallbackFontFamily.CreateFont(_fontPixelSize, FontStyle.Regular);
                    Console.WriteLine($"Terminal: Loaded fallback font from {fallbackFontPath}");
                }
                else
                {
                    Console.WriteLine($"Terminal: Fallback font not found at {fallbackFontPath}, will use main font only");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Terminal: Failed to load fallback font: {ex.Message}");
            }
        }

        #endregion

        #region Atlas Building

        /// <summary>
        /// Re-rasters the glyph set already loaded, for a change in how a glyph is <b>drawn</b>
        /// rather than in which glyphs there are.
        ///
        /// <para><see cref="BuildAtlas"/> alone cannot do this: it early-returns when the set is
        /// unchanged, which is right for its usual caller and wrong here — the emboldening pen
        /// (<c>Config.Terminal.GlyphStrokeFactor</c>) is baked into the raster, so every pixel of
        /// an identical glyph set can be stale. The Settings screen's weight row is the one caller.</para>
        ///
        /// <para><see cref="Version"/> is bumped like any rebuild, which is what makes both
        /// terminal renderers re-lay their instance buffers against the new layout.</para>
        /// </summary>
        public void Rebuild()
        {
            string glyphSet = _currentGlyphSet;
            _currentGlyphSet = "";   // defeat BuildAtlas's no-change early return
            BuildAtlas(glyphSet);
        }

        /// <summary>
        /// Builds or rebuilds the texture atlas with the specified glyph set
        /// </summary>
        public void BuildAtlas(string glyphSet)
        {
            if (string.IsNullOrEmpty(glyphSet))
                glyphSet = DEFAULT_GLYPH_SET;

            // Remove duplicates while preserving order
            var uniqueGlyphs = new HashSet<char>();
            var cleanGlyphSet = "";
            foreach (char c in glyphSet)
            {
                if (uniqueGlyphs.Add(c))
                {
                    cleanGlyphSet += c;
                }
            }

            if (cleanGlyphSet == _currentGlyphSet)
                return; // No change needed

            // File only. The atlas is rebuilt whenever the glyph set changes — about ninety times
            // in a short session — so on the console these two lines were a third of everything
            // printed, and they say nothing a player or a bug report needs.
            Cathedral.GameLog.WriteToFileOnly($"Terminal: Building atlas with {cleanGlyphSet.Length} glyphs");

            // Dispose old texture
            if (_textureId != 0)
            {
                GL.DeleteTexture(_textureId);
                _textureId = 0;
            }

            // Clear old glyph mapping
            _glyphMap.Clear();

            // Calculate atlas dimensions (add padding between cells)
            int glyphCount = cleanGlyphSet.Length;
            int cols = (int)Math.Ceiling(Math.Sqrt(glyphCount));
            int rows = (int)Math.Ceiling((float)glyphCount / cols);
            int cellWithPadding = _cellSize + GlyphPadding;
            int atlasWidth = cols * cellWithPadding;
            int atlasHeight = rows * cellWithPadding;

            // Create atlas image
            using var atlasImage = new Image<Rgba32>(atlasWidth, atlasHeight, Color.Transparent);

            // Render each glyph
            for (int i = 0; i < glyphCount; i++)
            {
                char glyph = cleanGlyphSet[i];
                int col = i % cols;
                int row = i / cols;
                int x = col * cellWithPadding + GlyphPadding / 2;
                int y = row * cellWithPadding + GlyphPadding / 2;

                // Render glyph to atlas
                RenderGlyphToAtlas(atlasImage, glyph, x, y);

                // Store glyph info with UV inset to avoid sampling padding
                float uvInset = 0.5f; // Half pixel inset in texture space
                var glyphInfo = new GlyphInfo(
                    glyph,
                    (float)(x + uvInset) / atlasWidth,
                    (float)(y + uvInset) / atlasHeight,
                    (float)(_cellSize - uvInset * 2) / atlasWidth,
                    (float)(_cellSize - uvInset * 2) / atlasHeight
                );
                
                _glyphMap[glyph] = glyphInfo;
            }

            // Upload to GPU
            _textureId = CreateTexture(atlasImage);
            _currentGlyphSet = cleanGlyphSet;
            Version++;

            Cathedral.GameLog.WriteToFileOnly($"Terminal: Atlas built successfully - {cols}x{rows} grid, {atlasWidth}x{atlasHeight} pixels");
        }

        private void RenderGlyphToAtlas(Image<Rgba32> atlas, char glyph, int x, int y)
        {
            if (_font == null)
                return;

            // The middle dots of a braille cell are the map's vignettes, a quarter of a cell each:
            // drawn as round dots, one centred in each quarter (MiddleDots.Diameter keeps them apart), not the font's, which are a third of its size
            // and sit above its middle.
            if (MiddleDots.IsDots(glyph))
            {
                RenderDots(atlas, glyph, x, y);
                return;
            }

            // Nothing to draw: half an emoji, a zero-width character. An empty cell, not a box.
            if (!GlyphFonts.IsDrawable(glyph))
                return;

            // The font that has the glyph draws it; the fallback list is only a preference.
            Font baseFont = GlyphFonts.Choose(glyph, _font, _fallbackFont);

            // Get glyph-specific size factor from config
            float sizeFactor = Cathedral.Config.GlyphSizeFactors.GetFactor(glyph);
            
            // Create font with adjusted size if needed
            Font fontToUse = baseFont;
            if (sizeFactor != 1.0f)
            {
                int adjustedSize = (int)(_fontPixelSize * sizeFactor);
                fontToUse = baseFont.Family.CreateFont(adjustedSize, FontStyle.Regular);
            }

            // Emboldening: stroke the outline as well as filling it. See Config.Terminal
            // .GlyphStrokeFactor — the raster is minified to the on-screen cell, and FreeMono's
            // hairline stems do not survive that. Scaled off the font actually used, so a glyph
            // shrunk by its size factor is not stroked proportionally heavier than its neighbours.
            //
            // The per-glyph scale then thins (or fattens) one glyph against the rest at whatever
            // weight the player chose — the dice use it, because a face rastered at 1.80 has stems
            // 1.80x wide before the pen touches it and does not need the help the pen was added to
            // give. See Config.GlyphSizeFactors.StrokeScales.
            float strokeWidth = fontToUse.Size
                              * Cathedral.Config.Terminal.GlyphStrokeFactor
                              * Cathedral.Config.GlyphSizeFactors.GetStrokeScale(glyph);

            atlas.Mutate(ctx =>
            {
                var textOptions = new RichTextOptions(fontToUse)
                {
                    Origin = new PointF(x + _cellSize / 2f, y + _cellSize / 2f),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };

                // Use white color for the glyph (we'll tint it with fragment shader)
                if (strokeWidth > 0f)
                    ctx.DrawText(textOptions, glyph.ToString(), Brushes.Solid(Color.White), Pens.Solid(Color.White, strokeWidth));
                else
                    ctx.DrawText(textOptions, glyph.ToString(), Color.White);
            });
        }

        /// <summary>The four dots of a <see cref="MiddleDots"/> glyph, each centred in its quarter of the cell.</summary>
        private void RenderDots(Image<Rgba32> atlas, char glyph, int x, int y)
        {
            int bits = MiddleDots.BitsOf(glyph);
            float c = _cellSize;
            float r = c * MiddleDots.Diameter / 2f;
            atlas.Mutate(ctx =>
            {
                for (int q = 0; q < 4; q++)
                {
                    if ((bits >> q & 1) == 0) continue;
                    float cx = x + c * (q % 2 == 0 ? MiddleDots.Near : MiddleDots.Far);
                    float cy = y + c * (q < 2 ? MiddleDots.Near : MiddleDots.Far);
                    ctx.Fill(Color.White, new SixLabors.ImageSharp.Drawing.EllipsePolygon(cx, cy, r));
                }
            });
        }

        private int CreateTexture(Image<Rgba32> image)
        {
            // Convert image to byte array
            var pixels = new byte[image.Width * image.Height * 4];
            image.CopyPixelDataTo(pixels);

            // Create OpenGL texture
            int textureId = GL.GenTexture();
            GL.BindTexture(TextureTarget.Texture2D, textureId);

            // Upload texture data
            GL.TexImage2D(
                TextureTarget.Texture2D,
                0,
                PixelInternalFormat.Rgba,
                image.Width,
                image.Height,
                0,
                PixelFormat.Rgba,
                PixelType.UnsignedByte,
                pixels
            );

            // The mip chain is what makes Config.Terminal.AtlasSupersample worth anything. A plain
            // Linear min filter reads a 2x2 texel neighbourhood however far it is minifying, so a
            // 70-texel cell landing on a 23px quad would sample two texels in three and alias;
            // LinearMipmapLinear averages the whole footprint instead, which is the entire point of
            // rastering above the on-screen size. Generated after the upload, so it covers the
            // image that was actually uploaded.
            GL.GenerateMipmap(GenerateMipmapTarget.Texture2D);

            // Set texture parameters
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.LinearMipmapLinear);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Linear);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.ClampToEdge);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.ClampToEdge);

            GL.BindTexture(TextureTarget.Texture2D, 0);

            return textureId;
        }

        #endregion

        #region Glyph Lookup

        /// <summary>
        /// Gets glyph information for the specified character.
        /// If the character is not in the current atlas, it will be added and the atlas rebuilt.
        /// </summary>
        public GlyphInfo GetGlyph(char c)
        {
            // Check if glyph is already in atlas
            if (_glyphMap.TryGetValue(c, out var existingGlyph))
            {
                return existingGlyph;
            }

            // Add new glyph and rebuild atlas. File only, like the two build lines: this fires in
            // bursts whenever a screen introduces new box-drawing or body-art characters.
            //
            // Reaching here mid-fill is what EnsureGlyphs exists to avoid — see Version. A caller
            // filling a buffer of cached UVs must ensure the whole set FIRST, in one rebuild, or
            // everything it wrote before this line is left pointing at the old layout.
            Cathedral.GameLog.WriteToFileOnly($"Terminal: Adding new glyph '{c}' to atlas");
            string newGlyphSet = _currentGlyphSet + c;
            BuildAtlas(newGlyphSet);

            // Try again (should succeed now)
            if (_glyphMap.TryGetValue(c, out var newGlyph))
            {
                return newGlyph;
            }

            // Fallback to space character if something went wrong
            Console.WriteLine($"Terminal: Warning - failed to add glyph '{c}', using space");
            return _glyphMap.TryGetValue(' ', out var spaceGlyph) ? spaceGlyph : new GlyphInfo();
        }

        /// <summary>
        /// Checks if a character is available in the current atlas
        /// </summary>
        public bool HasGlyph(char c)
        {
            return _glyphMap.ContainsKey(c);
        }

        /// <summary>
        /// Adds a set of characters to the atlas if not already present, in <b>one</b> rebuild.
        /// Returns true when the atlas was rebuilt, which invalidates every UV previously handed
        /// out — see <see cref="Version"/>.
        /// </summary>
        public bool EnsureGlyphs(IEnumerable<char> characters)
        {
            HashSet<char>? newChars = null;
            foreach (char c in characters)
            {
                if (_glyphMap.ContainsKey(c)) continue;
                (newChars ??= new HashSet<char>()).Add(c);
            }

            if (newChars == null) return false;

            var sb = new System.Text.StringBuilder(_currentGlyphSet);
            foreach (char c in newChars) sb.Append(c);
            BuildAtlas(sb.ToString());
            return true;
        }

        #endregion

        #region Utility

        /// <summary>
        /// Gets all glyphs currently in the atlas
        /// </summary>
        public IEnumerable<char> GetAllGlyphs()
        {
            return _glyphMap.Keys;
        }

        /// <summary>
        /// Calculates the average character aspect ratio (height/width) for typical characters.
        /// This is used for aspect ratio correction when converting images to text.
        /// Returns 0 if calculation fails.
        /// </summary>
        public float GetCharacterAspectRatio()
        {
            if (_font == null)
                return 0;

            try
            {
                // Measure a representative set of characters
                string testChars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
                float totalAspect = 0;
                int count = 0;

                foreach (char c in testChars)
                {
                    // Measure the character bounds
                    var bounds = TextMeasurer.MeasureSize(c.ToString(), new TextOptions(_font));
                    
                    if (bounds.Width > 0 && bounds.Height > 0)
                    {
                        totalAspect += bounds.Height / bounds.Width;
                        count++;
                    }
                }

                if (count > 0)
                {
                    float avgAspect = totalAspect / count;
                    Console.WriteLine($"Terminal: Measured character aspect ratio: {avgAspect:F2} (height/width)");
                    return avgAspect;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Terminal: Failed to calculate character aspect ratio: {ex.Message}");
            }

            return 0;
        }

        /// <summary>
        /// Gets detailed information about the atlas for debugging
        /// </summary>
        public string GetAtlasInfo()
        {
            if (_textureId == 0)
                return "No atlas loaded";

            GL.BindTexture(TextureTarget.Texture2D, _textureId);
            GL.GetTexLevelParameter(TextureTarget.Texture2D, 0, GetTextureParameter.TextureWidth, out int width);
            GL.GetTexLevelParameter(TextureTarget.Texture2D, 0, GetTextureParameter.TextureHeight, out int height);
            GL.BindTexture(TextureTarget.Texture2D, 0);

            return $"Atlas: {width}x{height}px, {_glyphMap.Count} glyphs, Cell: {_cellSize}px, Font: {_fontPixelSize}px";
        }

        #endregion

        #region Disposal

        public void Dispose()
        {
            if (!_disposed)
            {
                if (_textureId != 0)
                {
                    GL.DeleteTexture(_textureId);
                    _textureId = 0;
                }

                _glyphMap.Clear();
                _font = null;
                _disposed = true;
            }
        }

        #endregion
    }
}