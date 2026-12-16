// GlyphSphereCore.cs - Core rendering engine for the glyph sphere
// Contains OpenGL functionality, shaders, mesh generation, camera controls, and mouse collision detection
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;
using SixLabors.Fonts;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using SixLabors.ImageSharp.Drawing.Processing;
using Cathedral.Pathfinding;
using Cathedral.Engine;

using Vector3 = OpenTK.Mathematics.Vector3;
using Vector4 = OpenTK.Mathematics.Vector4;
using Matrix4 = OpenTK.Mathematics.Matrix4;

namespace Cathedral.Glyph
{
    public class GlyphSphereCore : GameWindow
    {
        // GL objects
        int program;
        int vao, vbo, ebo;
        int instanceVbo;
        int glyphTexture;
        int indexCount;
        
        // UI rendering (separate pass)
        int uiProgram; // Yellowscale shader for UI elements
        int uiVao;
        int uiInstanceVbo;
        int worldProgram; // Grayscale shader for world elements
        int darkWorldProgram; // Dark grayscale shader for world during narration
        
        // Background sphere (opaque backdrop)
        int backgroundProgram;
        int backgroundVao, backgroundVbo, backgroundEbo;
        int backgroundIndexCount;

        // Debug rendering
        int debugProgram;
        int debugVao, debugVbo;
        List<Vector3> debugVertices = new List<Vector3>();
        List<Vector3> debugColors = new List<Vector3>();

        // Data
        List<Vertex> vertices = new List<Vertex>();
        List<uint> indices = new List<uint>();
        GlyphInfo[] glyphInfos = null!;
        int instanceCount = 0;
        int worldInstanceCount = 0;
        int uiInstanceCount = 0;

        // Camera system
        private Camera _camera;
        
        // Mouse interaction
        int hoveredVertexIndex = -1;

        // The moon under the cursor while the sky is being chosen from, so MoonHovered fires on
        // change rather than on every mouse move.
        private int _hoveredMoon = -1;
        int lastHoveredVertexIndex = -2;
        private bool _worldInteractionsEnabled = true;
        private bool _isNarrationMode = false; // Track if in narration/location interaction mode
        
        // Debug visualization
        Vector3 debugCameraPos = Vector3.Zero;
        Vector3 debugRayOrigin = Vector3.Zero;
        Vector3 debugRayDirection = Vector3.Zero;
        Vector3 debugIntersectionPoint = Vector3.Zero;
        OpenTK.Mathematics.Vector2 debugMousePos = OpenTK.Mathematics.Vector2.Zero;
        bool debugShowMarkers = false; // Toggle with 'M' key - enabled by default for protagonist debugging
        int debugProtagonistVertex = -1; // Track protagonist vertex for debug ray
        
        // Debug shader modes
        int debugShaderMode = 0; // 0=normal, 1=vertex colors only, 2=texture only, 3=wireframe, 4=grayscale
        int debugProgram1, debugProgram2, debugProgram3, debugProgram4;

        // Update timing state
        private float updateTimer = 0.0f;

        // Pathfinding
        private GlyphSphereGraph? _graph;
        private PathfindingService? _pathfindingService;

        // Decorative sky and cloud layers
        private SkyCloudRenderer? _skyCloudRenderer;

        // Final full-screen shader layer (dither). Off by default; F/G/H cycle it.
        private readonly PostProcessRenderer _postProcess = new();

        /// <summary>The final shader layer, so game code can drive it without keyboard input.</summary>
        public PostProcessRenderer PostProcess => _postProcess;

        /// <summary>
        /// Sets the cloud rotation speed multiplier (1.0 = normal, 5.0 = 5x faster).
        /// </summary>
        public void SetCloudSpeedMultiplier(float multiplier)
        {
            if (_skyCloudRenderer != null)
                _skyCloudRenderer.SpeedMultiplier = multiplier;
        }

        // Events for interface interaction
        public event Action<int, OpenTK.Mathematics.Vector2>? VertexHovered;
        public event Action<int, OpenTK.Mathematics.Vector2>? VertexClicked;
        public event System.Action? CoreLoaded;
        public event Action<float>? UpdateRequested;
        public event Action<float>? MouseWheelScrolled;
        
        /// <summary>
        /// Fired before any mouse click handling. Subscribers can set Handled to true to consume the click.
        /// Used for UI elements like popups that may extend outside normal terminal bounds.
        /// </summary>
        public event Func<OpenTK.Mathematics.Vector2, MouseButton, bool>? GlobalMouseClicked;
        
        /// <summary>
        /// Enables or disables 3D world vertex interactions (hover highlighting, vertex detection)
        /// </summary>
        public void SetWorldInteractionsEnabled(bool enabled)
        {
            _worldInteractionsEnabled = enabled;
            if (!enabled)
            {
                hoveredVertexIndex = -1; // Clear hover state
            }
        }
        
        /// <summary>
        /// Sets whether the game is in narration/location interaction mode.
        /// When true, uses dark grayscale shader for world to emphasize terminal UI.
        /// </summary>
        public void SetNarrationMode(bool isNarration)
        {
            _isNarrationMode = isNarration;
        }

        /// <summary>
        /// Whether the world — the glyph sphere, its opaque backdrop and the clouds over it — is
        /// drawn at all. False leaves the star sphere alone in the frame.
        ///
        /// <para>Not a darkening, which is what <see cref="SetNarrationMode"/> does: the backdrop
        /// sphere exists precisely to hide the stars behind the world, so a world that is merely dim
        /// still blocks the sky. The world-selection screen needs the whole sky, and before a world
        /// has been generated at all there is nothing to draw but an unpainted sphere.</para>
        /// </summary>
        public bool WorldRenderEnabled { get; set; } = true;

        /// <summary>
        /// Whether the star sphere is drawn. Off while a screen is to be black to its edges: the
        /// terminal is square and the window is not, so the sky shows in the margins beside it
        /// whatever the terminal paints.
        /// </summary>
        public bool SkyRenderEnabled { get; set; } = true;

        /// <summary>
        /// When true, mouse movement and clicks are tested against the moons in the sky instead of
        /// the vertices of the world, raising <see cref="MoonHovered"/> and <see cref="MoonClicked"/>.
        /// Set only by the world-selection screen.
        /// </summary>
        public bool SkySelectionEnabled { get; set; } = false;

        /// <summary>Fires with the ordinal of the moon under the cursor, or -1 when none is.</summary>
        public event Action<int>? MoonHovered;

        /// <summary>
        /// Fires with the ordinal of a clicked moon, or <b>-1 when the click landed on empty sky</b>.
        /// The empty case is not nothing: it is how a choice is taken back, the same way clicking off
        /// a selection dismisses it anywhere else.
        /// </summary>
        public event Action<int>? MoonClicked;

        /// <summary>How many moons the sky holds; 0 before the sky renderer has initialised.</summary>
        public int MoonCount => _skyCloudRenderer?.MoonCount ?? 0;

        /// <summary>The moon currently blanked out of the sky, or -1.</summary>
        public int HiddenMoon => _skyCloudRenderer?.HiddenMoon ?? -1;

        /// <summary>Lights the moon at <paramref name="ordinal"/> under the cursor; -1 lights none.</summary>
        public void HighlightMoon(int ordinal) => _skyCloudRenderer?.SetHighlightedMoon(ordinal);

        /// <summary>Marks the moon at <paramref name="ordinal"/> as chosen; -1 chooses none.</summary>
        public void SelectMoon(int ordinal) => _skyCloudRenderer?.SetSelectedMoon(ordinal);

        /// <summary>Blanks the moon at <paramref name="ordinal"/> out of the sky; -1 blanks none.</summary>
        public void HideMoon(int ordinal) => _skyCloudRenderer?.SetHiddenMoon(ordinal);

        /// <summary>
        /// The ordinal of the moon nearest <paramref name="mousePos"/> on screen, or -1 when the
        /// cursor is not near one.
        ///
        /// <para>Screen-space rather than the ray/sphere intersection the world uses: a moon is a
        /// billboard on a sphere of radius 400 with the camera inside it, so "how far is the cursor
        /// from it in pixels" is both the cheaper question and the one the player is actually
        /// asking. The blanked moon is skipped — it is not in the sky to be clicked.</para>
        /// </summary>
        public int FindMoonAtScreen(OpenTK.Mathematics.Vector2 mousePos)
        {
            if (_skyCloudRenderer == null || ClientSize.X <= 0 || ClientSize.Y <= 0) return -1;

            var view = GetViewMatrix();
            var proj = Matrix4.CreatePerspectiveFieldOfView(
                MathHelper.DegreesToRadians(60f), (float)ClientSize.X / ClientSize.Y,
                Config.GlyphSphere.NearClipPlane, Config.GlyphSphere.FarClipPlane);
            var viewProj = view * proj;

            float radius = Config.SkyCloud.MoonPickPixelRadius;
            float bestDist = radius * radius;
            int best = -1;

            for (int i = 0; i < _skyCloudRenderer.MoonCount; i++)
            {
                if (i == _skyCloudRenderer.HiddenMoon) continue;

                var clip = new Vector4(_skyCloudRenderer.MoonPosition(i), 1.0f) * viewProj;
                if (clip.W <= 0) continue;

                float ndcX = clip.X / clip.W, ndcY = clip.Y / clip.W;
                if (ndcX < -1 || ndcX > 1 || ndcY < -1 || ndcY > 1) continue;

                float sx = (ndcX + 1.0f) * 0.5f * ClientSize.X;
                float sy = (1.0f - ndcY) * 0.5f * ClientSize.Y;

                float dx = sx - mousePos.X, dy = sy - mousePos.Y;
                float d2 = dx * dx + dy * dy;
                if (d2 < bestDist)
                {
                    bestDist = d2;
                    best = i;
                }
            }
            return best;
        }

        /// <summary>
        /// The screen position of a moon, for the CLI: a script drives the selection screen through
        /// the same hover-then-click path a player does, and needs a pixel to aim at. Returns false
        /// when the moon is behind the camera or off screen.
        /// </summary>
        public bool TryGetMoonScreenPosition(int ordinal, out OpenTK.Mathematics.Vector2 screen)
        {
            screen = OpenTK.Mathematics.Vector2.Zero;
            if (_skyCloudRenderer == null || ordinal < 0 || ordinal >= _skyCloudRenderer.MoonCount) return false;
            if (ClientSize.X <= 0 || ClientSize.Y <= 0) return false;

            var view = GetViewMatrix();
            var proj = Matrix4.CreatePerspectiveFieldOfView(
                MathHelper.DegreesToRadians(60f), (float)ClientSize.X / ClientSize.Y,
                Config.GlyphSphere.NearClipPlane, Config.GlyphSphere.FarClipPlane);
            var clip = new Vector4(_skyCloudRenderer.MoonPosition(ordinal), 1.0f) * (view * proj);
            if (clip.W <= 0) return false;

            float ndcX = clip.X / clip.W, ndcY = clip.Y / clip.W;
            if (ndcX < -1 || ndcX > 1 || ndcY < -1 || ndcY > 1) return false;

            screen = new OpenTK.Mathematics.Vector2(
                (ndcX + 1.0f) * 0.5f * ClientSize.X,
                (1.0f - ndcY) * 0.5f * ClientSize.Y);
            return true;
        }

        /// <summary>
        /// Drives the sky's hover and click at a screen position, for the CLI. Deliberately the same
        /// two calls <c>OnMouseMove</c> and <c>OnMouseDown</c> make, so a script that picks a moon
        /// goes through the same picking a player's cursor does rather than around it.
        /// </summary>
        public void CliPickSkyAt(OpenTK.Mathematics.Vector2 screen, bool click)
        {
            int moon = FindMoonAtScreen(screen);
            if (moon != _hoveredMoon)
            {
                _hoveredMoon = moon;
                MoonHovered?.Invoke(moon);
            }
            if (click) MoonClicked?.Invoke(moon);
        }

        /// <summary>
        /// A screen position with no moon near it and no terminal cell owning it, for the CLI's
        /// "click the empty dark" — the gesture that releases a choice. False when the view is so
        /// crowded that no such point exists, which the caller should report rather than guess at.
        /// </summary>
        public bool TryFindEmptySkyPoint(out OpenTK.Mathematics.Vector2 screen)
        {
            screen = OpenTK.Mathematics.Vector2.Zero;
            if (ClientSize.X <= 0 || ClientSize.Y <= 0) return false;

            // A coarse sweep rather than a search: the sky holds a few hundred moons across a whole
            // sphere, so almost any point is empty and the first probe nearly always answers.
            for (int gy = 1; gy < 8; gy++)
                for (int gx = 1; gx < 8; gx++)
                {
                    var p = new OpenTK.Mathematics.Vector2(
                        ClientSize.X * gx / 8f, ClientSize.Y * gy / 8f);
                    if (FindMoonAtScreen(p) >= 0) continue;
                    if (_terminal != null && _terminal.ConsumesMouseAt(p, ClientSize)) continue;
                    screen = p;
                    return true;
                }
            return false;
        }

        /// <summary>
        /// Turns the camera to put the moon at <paramref name="ordinal"/> in front of it. The CLI's
        /// way of reaching a moon that is behind the player's head, and the same yaw/pitch a player
        /// would arrive at with the arrow pad.
        /// </summary>
        public bool FaceMoon(int ordinal)
        {
            if (_skyCloudRenderer == null || ordinal < 0 || ordinal >= _skyCloudRenderer.MoonCount) return false;

            var p = Vector3.Normalize(_skyCloudRenderer.MoonPosition(ordinal));

            // The camera looks from -camDir * distance towards the origin, with camDir built from
            // yaw/pitch exactly as below — so facing a point means solving that for the point.
            float pitch = MathHelper.RadiansToDegrees(MathF.Asin(Math.Clamp(p.Y, -1f, 1f)));
            float yaw   = MathHelper.RadiansToDegrees(MathF.Atan2(p.Z, p.X));
            _camera.SetCameraParameters(yaw, Math.Clamp(pitch, -85f, 85f), _camera.Distance);
            return true;
        }
        
        // Terminal HUD
        private Cathedral.Terminal.TerminalHUD? _terminal;
        
        // Popup Terminal HUD (mouse-following)
        private Cathedral.Terminal.PopupTerminalHUD? _popupTerminal;

        public GlyphSphereCore(GameWindowSettings g, NativeWindowSettings n, Camera camera) : base(g, n)
        {
            _camera = camera ?? throw new ArgumentNullException(nameof(camera));
        }
        
        /// <summary>
        /// Gets the terminal HUD instance, or null if not initialized
        /// </summary>
        public Cathedral.Terminal.TerminalHUD? Terminal => _terminal;
        
        /// <summary>
        /// Gets the popup terminal HUD instance, or null if not initialized
        /// </summary>
        public Cathedral.Terminal.PopupTerminalHUD? PopupTerminal => _popupTerminal;

        // ── Virtual pointer (--record) ────────────────────────────────────────

        /// <summary>
        /// When true, the operating system's mouse is ignored and only <see cref="InjectPointerMove"/>
        /// and its siblings move the pointer. Set by <c>--record</c>, whose window is driven by a
        /// script while the developer keeps using their own mouse on other windows.
        /// </summary>
        public bool VirtualPointerOnly { get; set; }

        /// <summary>The injected pointer position, or null when no pointer has been injected yet.</summary>
        public OpenTK.Mathematics.Vector2? VirtualPointer { get; private set; }

        /// <summary>Where the game believes the pointer is: the injected one under --record, the OS one otherwise.</summary>
        public OpenTK.Mathematics.Vector2 PointerPosition =>
            VirtualPointerOnly ? VirtualPointer ?? new OpenTK.Mathematics.Vector2(-1, -1) : MousePosition;

        /// <summary>Moves the virtual pointer, through exactly the path a real mouse move takes.</summary>
        public void InjectPointerMove(OpenTK.Mathematics.Vector2 position)
        {
            VirtualPointer = position;
            HandlePointerMove(position);
        }

        /// <summary>Presses a button at the virtual pointer, through exactly the path a real press takes.</summary>
        public void InjectPointerDown(MouseButton button = MouseButton.Left)
        {
            if (VirtualPointer is { } p) HandlePointerDown(p, button);
        }

        /// <summary>Releases a button, through exactly the path a real release takes.</summary>
        public void InjectPointerUp(MouseButton button = MouseButton.Left) => HandlePointerUp(button);

        /// <summary>Turns the wheel, through exactly the path a real wheel takes.</summary>
        public void InjectWheel(float offsetY) => MouseWheelScrolled?.Invoke(offsetY);

        /// <summary>
        /// Receives every finished frame before it is presented — what <c>--record</c> films. The sink
        /// names the framebuffer the frame is resolved into, reads it back, and presents it itself.
        /// </summary>
        public IFrameSink? FrameSink { get; set; }

        /// <summary>
        /// The pixel a player would click to pick <paramref name="vertexIndex"/> on the sphere, or false
        /// when no such pixel exists from this camera angle (behind the globe, off screen, or always
        /// beaten by a neighbour). Verified with the same picking a click uses, so the pixel returned is
        /// one that really selects the vertex rather than one that merely projects near it.
        /// </summary>
        public bool TryGetClickableVertexPixel(int vertexIndex, out OpenTK.Mathematics.Vector2 screen)
        {
            screen = OpenTK.Mathematics.Vector2.Zero;
            if (vertexIndex < 0 || vertexIndex >= vertices.Count || ClientSize.X <= 0 || ClientSize.Y <= 0) return false;

            var view = GetViewMatrix();
            var proj = Matrix4.CreatePerspectiveFieldOfView(MathHelper.DegreesToRadians(60f), (float)ClientSize.X / ClientSize.Y,
                                                            Config.GlyphSphere.NearClipPlane, Config.GlyphSphere.FarClipPlane);
            var clip = new Vector4(vertices[vertexIndex].Position, 1.0f) * (view * proj);
            if (clip.W <= 0) return false;
            float ndcX = clip.X / clip.W, ndcY = clip.Y / clip.W;
            if (ndcX < -1 || ndcX > 1 || ndcY < -1 || ndcY > 1) return false;
            var centre = new OpenTK.Mathematics.Vector2((ndcX + 1.0f) * 0.5f * ClientSize.X, (1.0f - ndcY) * 0.5f * ClientSize.Y);

            // The projected centre usually picks its own vertex; when a neighbour wins it, a small spiral
            // around it finds the pixel that does not.
            for (int r = 0; r <= 12; r += 2)
                for (int k = 0; k < (r == 0 ? 1 : 8); k++)
                {
                    float a = k * MathF.PI / 4f;
                    var p = centre + new OpenTK.Mathematics.Vector2(MathF.Cos(a), MathF.Sin(a)) * r;
                    if (_terminal != null && _terminal.ConsumesMouseAt(p, ClientSize)) continue;
                    int hit = FindVertexByMagentaRayIntersection(p);
                    if (hit == -1) hit = FindClosestVertexInScreenSpace(p);
                    if (hit != vertexIndex) continue;
                    screen = p;
                    return true;
                }
            return false;
        }

        /// <summary>
        /// Gets the currently hovered vertex index, or -1 if no vertex is hovered
        /// </summary>
        public int HoveredVertexIndex => hoveredVertexIndex;

        // Public interface for vertex manipulation
        public int VertexCount => vertices.Count;
        public Vector3 GetVertexPosition(int index) => vertices[index].Position;
        public float GetVertexNoise(int index) => (index >= 0 && index < vertices.Count) ? vertices[index].Noise : 0f;

        /// <summary>
        /// Re-derives everything the sphere itself takes from the master seed, for a new run in the
        /// same process. The mesh is untouched — it is a fixed icosphere and carries no randomness.
        ///
        /// <para>Two things are seeded here and are easy to miss, because neither lives in
        /// <c>GenerateWorld</c>: the per-vertex pathfinding <c>Noise</c> set in <see cref="BuildSphere"/>,
        /// and the per-edge jitter that <c>GlyphSphereGraph.ComputeEdgeJitter</c> derives whenever the
        /// graph is built. Regenerating only the terrain would lay a brand-new world over the previous
        /// world's travel costs — passable-looking, and quietly wrong.</para>
        ///
        /// <para>The jitter needs no explicit work: it is computed from the master seed at graph-build
        /// time, so rebuilding the graph picks up the new seed by itself.</para>
        /// </summary>
        public void RebuildForNewSeed()
        {
            var random = new Random(GameRng.DerivedSeed("pathfinding-noise"));
            for (int i = 0; i < vertices.Count; i++)
            {
                var v = vertices[i];
                v.Noise = (float)random.NextDouble();
                vertices[i] = v;
            }

            InitializePathfinding();
            Console.WriteLine("GlyphSphereCore: pathfinding noise and graph rebuilt for the new seed.");
        }
        
        // Public access to camera for external control
        /// <summary>
        /// Gets the camera instance for external manipulation.
        /// This allows you to control camera settings, respond to events, or implement custom camera behaviors.
        /// </summary>
        public Camera Camera => _camera;
        
        private string currentGlyphSet = Config.GlyphSphere.DefaultGlyph.ToString();
        
        public void SetVertexGlyph(int index, char glyph, Vector4 color, float size = 1.0f, bool isUIElement = false)
        {
            if (index >= 0 && index < vertices.Count)
            {
                // Find glyph index in the current glyph set
                int glyphIndex = currentGlyphSet.IndexOf(glyph);
                if (glyphIndex == -1) 
                {
                    // If glyph not found, add it to the set; the atlas is rebuilt once, before it is
                    // next read (UpdateInstanceBuffer). Rebuilding here made world generation redraw
                    // the whole atlas, fonts reloaded from disk, once per new character — seconds of
                    // ImageSharp per world for intermediate atlases nothing ever drew.
                    currentGlyphSet += glyph;
                    _glyphAtlasStale = true;
                    glyphIndex = currentGlyphSet.Length - 1;
                }
                
                vertices[index] = new Vertex 
                { 
                    Position = vertices[index].Position,
                    GlyphIndex = glyphIndex,
                    GlyphChar = glyph,
                    Noise = vertices[index].Noise,
                    Color = color,
                    Size = size,
                    IsUIElement = isUIElement
                };
            }
        }
        
        /// <summary>
        /// Sets a vertex glyph using BiomeType/LocationType data, automatically using the appropriate size factor
        /// </summary>
        public void SetVertexBiome(int index, string biomeName, Vector4? colorOverride = null)
        {
            if (Cathedral.Glyph.Microworld.BiomeDatabase.Biomes.TryGetValue(biomeName, out var biome))
            {
                Vector4 color = colorOverride ?? new Vector4(biome.Color.X / 255f, biome.Color.Y / 255f, biome.Color.Z / 255f, 1.0f);
                SetVertexGlyph(index, biome.Glyph, color, biome.Size);
            }
        }
        
        /// <summary>
        /// Sets a vertex glyph using LocationType data, automatically using the appropriate size factor
        /// </summary>
        public void SetVertexLocation(int index, string locationName, Vector4? colorOverride = null)
        {
            if (Cathedral.Glyph.Microworld.BiomeDatabase.Locations.TryGetValue(locationName, out var location))
            {
                Vector4 color = colorOverride ?? new Vector4(location.Color.X / 255f, location.Color.Y / 255f, location.Color.Z / 255f, 1.0f);
                SetVertexGlyph(index, location.Glyph, color, location.Size);
            }
        }
        
        /// <summary>
        /// The radius, in world units, within which a ray is taken to have hit a vertex's glyph.
        ///
        /// <para><b>This is the drawn size, and it has to stay that way.</b> The vertex shader
        /// scales each quad by <c>QuadSize * VertexShaderSizeMultiplier * WorldGlyphScale</c>, and
        /// the world is clicked by finding the nearest vertex inside this radius — so the moment
        /// the size became a player setting, a fixed radius here would mean the hit target no
        /// longer matched the picture: enlarged glyphs unclickable at their edges, shrunken ones
        /// answering clicks on bare ground between them. Both are silent, and neither is reachable
        /// by a CLI script, which injects a vertex index and never runs the picking maths at all.</para>
        /// </summary>
        public static float WorldGlyphPickRadius
            => Config.GlyphSphere.QuadSize
             * Config.GlyphSphere.VertexShaderSizeMultiplier
             * Config.GlyphSphere.WorldGlyphScale;

        /// <summary>
        /// Sets the two uniforms the world-glyph settings drive, on whichever program is about to
        /// draw. Every sphere program shares one vertex shader and thresholds the atlas the same
        /// way, so both apply to all of them — including the debug variants, which would otherwise
        /// draw at a different size from the game the moment a player touched the size row.
        ///
        /// <para>Both lookups are guarded: <c>GL.Uniform1(-1, …)</c> is a defined no-op, but a
        /// missing uniform is then completely silent, which is the failure the terminal renderer
        /// grew a warning for. Here the shaders are built from strings in this same file, so a
        /// missing one means an edit went astray rather than a build drifting.</para>
        /// </summary>
        private void SetWorldGlyphUniforms(int shaderProgram)
        {
            int scaleLoc = GL.GetUniformLocation(shaderProgram, "uGlyphScale");
            if (scaleLoc >= 0) GL.Uniform1(scaleLoc, Config.GlyphSphere.WorldGlyphScale);

            int cutoffLoc = GL.GetUniformLocation(shaderProgram, "uGlyphCutoff");
            if (cutoffLoc >= 0) GL.Uniform1(cutoffLoc, Config.GlyphSphere.WorldGlyphCutoff);
        }

        /// <summary>
        /// Re-rasters the sphere atlas at the current world weight, for a change in how a glyph is
        /// <b>drawn</b> rather than in which glyphs there are — the counterpart of
        /// <c>GlyphAtlas.Rebuild()</c>, and needed for the same reason: the emboldening pen is
        /// baked into the raster, so the Settings screen's world WEIGHT row would otherwise apply
        /// its cutoff half alone and do something subtler than it claims.
        /// </summary>
        public void RebuildGlyphAtlasForWeight() => RebuildGlyphAtlas(currentGlyphSet);

        /// <summary>Glyphs were added to <see cref="currentGlyphSet"/> since the atlas was built.</summary>
        private bool _glyphAtlasStale;

        /// <summary>A <c>--hidden</c> window draws one frame in this many. See <c>OnRenderFrame</c>.</summary>
        private const int HiddenDrawInterval = 6;
        private long _hiddenFrames;

        private void RebuildGlyphAtlas(string glyphSet)
        {
            _glyphAtlasStale = false;
            Cathedral.GameLog.WriteToFileOnly($"Rebuilding atlas with glyphs: \"{glyphSet}\"");
            
            // Dispose old texture
            if (glyphTexture != 0)
            {
                GL.DeleteTexture(glyphTexture);
            }
            
            // Build new atlas
            glyphInfos = BuildGlyphAtlas(glyphSet, Config.GlyphSphere.GlyphCellSize, Config.GlyphSphere.GlyphFontSize, out Image<Rgba32> atlasImage);
            glyphTexture = LoadTexture(atlasImage);
            atlasImage.Dispose();
            
            // Update texture uniform
            GL.ActiveTexture(TextureUnit.Texture0);
            GL.BindTexture(TextureTarget.Texture2D, glyphTexture);
            int texLoc = GL.GetUniformLocation(program, "uAtlas");
            GL.Uniform1(texLoc, 0);
        }

        protected override void OnLoad()
        {
            base.OnLoad();

            // --hidden: take the window back off the screen. StartVisible=false is NOT sufficient
            // on its own — OpenTK maps the window during Run() whatever the setting said — so it is
            // hidden again here, once, at the first point where the window is known to exist.
            if (Cathedral.Config.Debug.HiddenWindow)
            {
                IsVisible = false;
                Console.WriteLine("Window: hidden after load (--hidden).");
            }
            GL.Enable(EnableCap.DepthTest);
            GL.Enable(EnableCap.Blend);
            GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);

            // Mirror the UI sound effects visually: every game event that fires a sound
            // also pulses the dither. Only queues a request; the pulse itself is applied
            // on the render thread in OnRenderFrame.
            Cathedral.Audio.AmbianceEngine.GameEventFired += _postProcess.TriggerPulse;

            // Build shader
            program = CreateProgram(vertexShaderSrc, fragmentShaderSrc);
            
            // Build debug shaders
            debugProgram1 = CreateProgram(vertexShaderSrc, debugFragmentSrc1); // vertex colors only
            debugProgram2 = CreateProgram(vertexShaderSrc, debugFragmentSrc2); // texture only
            debugProgram3 = CreateProgram(vertexShaderSrc, debugFragmentSrc3); // wireframe
            debugProgram4 = CreateProgram(vertexShaderSrc, debugFragmentSrc4); // grayscale
            
            // Build world and UI shaders
            worldProgram = CreateProgram(vertexShaderSrc, worldFragmentShaderSrc); // grayscale for world
            darkWorldProgram = CreateProgram(vertexShaderSrc, darkWorldFragmentShaderSrc); // dark grayscale for narration
            uiProgram = CreateProgram(vertexShaderSrc, uiFragmentShaderSrc); // yellowscale for UI

            // Build background sphere shader
            backgroundProgram = CreateProgram(backgroundVertexShaderSrc, backgroundFragmentShaderSrc);
            
            // Build debug rendering shader
            debugProgram = CreateProgram(debugVertexShaderSrc, debugFragmentShaderSrc);
            SetupDebugRendering();
            
            GL.UseProgram(program);
            
            // Build sphere with default glyphs (green dots)
            BuildSphere(Config.GlyphSphere.SphereSubdivisions, 0, Config.GlyphSphere.SphereRadius);
            
            // Create background sphere (90% radius, opaque)
            BuildBackgroundSphere(Config.GlyphSphere.SphereSubdivisions, 0, Config.GlyphSphere.SphereRadius * 0.98f);

            // Build glyph atlas with default glyph
            string defaultGlyphSet = Config.GlyphSphere.DefaultGlyph.ToString();
            Console.WriteLine($"Generated GlyphSet: \"{defaultGlyphSet}\" ({defaultGlyphSet.Length} characters)");
            glyphInfos = BuildGlyphAtlas(defaultGlyphSet, Config.GlyphSphere.GlyphCellSize, Config.GlyphSphere.GlyphFontSize, out Image<Rgba32> atlasImage);
            
            glyphTexture = LoadTexture(atlasImage);
            atlasImage.Dispose();

            // Create VBO/VAO for quad + instance data approach
            SetupInstancedRendering();
            SetupUIInstancedRendering();

            // Fill instance buffers now
            UpdateInstanceBuffer();

            // Set texture uniform
            GL.ActiveTexture(TextureUnit.Texture0);
            GL.BindTexture(TextureTarget.Texture2D, glyphTexture);
            int texLoc = GL.GetUniformLocation(program, "uAtlas");
            GL.Uniform1(texLoc, 0);

            GlfwErrors.Install();

            // The viewport is in framebuffer pixels; everything else is in ClientSize units (see DrawSurface)
            GL.Viewport(0, 0, FramebufferSize.X, FramebufferSize.Y);
            UpdateProjection();

            // For mouse click reading
            CursorState = CursorState.Normal;
            
            // Initialize pathfinding
            InitializePathfinding();
            
            // Initialize terminal HUD (100x30 for Location Travel Mode UI)
            try 
            {
                _terminal = new Cathedral.Terminal.TerminalHUD(
                    Config.Terminal.MainWidth, 
                    Config.Terminal.MainHeight, 
                    Config.Terminal.MainCellSize, 
                    Config.Terminal.MainFontSize);
                // Event handlers removed - terminal events will be handled by game modes
                
                // No border height correction needed - MousePosition is already client-relative in OpenTK 4.x
                // and we use ClientSize consistently for viewport/projection/mouse math
                
                // Terminal starts hidden - will be shown by game modes as needed
                _terminal.Visible = false;
                
                Console.WriteLine("Terminal: HUD integrated with GlyphSphereCore (100x30 for Location Travel Mode)");
                
                // Initialize popup terminal (30x30, shares atlas with main terminal)
                _popupTerminal = new Cathedral.Terminal.PopupTerminalHUD(
                    Config.Terminal.PopupWidth, 
                    Config.Terminal.PopupHeight, 
                    Config.Terminal.PopupCellSize, 
                    _terminal.Atlas,
                    Config.Terminal.MainWidth,
                    Config.Terminal.MainHeight);
                Console.WriteLine("Popup Terminal: HUD integrated with GlyphSphereCore (30x30 mouse-following)");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Terminal: Failed to initialize HUD - {ex.Message}");
                _terminal = null;
                _popupTerminal = null;
            }
            
            // Initialize decorative sky and cloud spheres
            try
            {
                _skyCloudRenderer = new SkyCloudRenderer();
                _skyCloudRenderer.Initialize();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"SkyCloudRenderer: Failed to initialize - {ex.Message}");
                _skyCloudRenderer = null;
            }
            
            // Log window info
            LogWindowInfo();
            
            // Fire loaded event for interface setup
            CoreLoaded?.Invoke();
        }
        
        #region Window Info
        
        private void LogWindowInfo()
        {
            Console.WriteLine($"Window Info - Client: {ClientSize.X}x{ClientSize.Y}, Total: {Size.X}x{Size.Y}");
        }
        
        #endregion

        #region Terminal Management
        
        // DEPRECATED: Old terminal demo setup - replaced by LocationTravelMode system
        // Kept for reference but no longer called
        /*
        private void SetupTerminalDemo()
        {
            if (_terminal == null) return;
            
            // Clear terminal
            _terminal.Clear();
            
            // Draw title box
            _terminal.DrawBox(2, 2, 76, 5, Cathedral.Terminal.Utils.BoxStyle.Double, 
                              Cathedral.Terminal.Utils.Colors.Cyan, Cathedral.Terminal.Utils.Colors.Black);
            _terminal.CenteredText(3, "CATHEDRAL GLYPH SPHERE", Cathedral.Terminal.Utils.Colors.Yellow, Cathedral.Terminal.Utils.Colors.Black);
            _terminal.CenteredText(4, "Terminal HUD Integration Demo", Cathedral.Terminal.Utils.Colors.White, Cathedral.Terminal.Utils.Colors.Black);
            _terminal.CenteredText(5, "Click on terminal cells or sphere vertices to interact", Cathedral.Terminal.Utils.Colors.Gray, Cathedral.Terminal.Utils.Colors.Black);
            
            // Draw info panel
            _terminal.DrawBox(2, 8, 35, 10, Cathedral.Terminal.Utils.BoxStyle.Single, 
                              Cathedral.Terminal.Utils.Colors.Green, Cathedral.Terminal.Utils.Colors.Black);
            _terminal.Text(3, 9, "Controls:", Cathedral.Terminal.Utils.Colors.Green, Cathedral.Terminal.Utils.Colors.Black);
            _terminal.Text(3, 10, "• Mouse: Rotate camera", Cathedral.Terminal.Utils.Colors.White, Cathedral.Terminal.Utils.Colors.Black);
            _terminal.Text(3, 11, "• Scroll: Zoom in/out", Cathedral.Terminal.Utils.Colors.White, Cathedral.Terminal.Utils.Colors.Black);
            _terminal.Text(3, 12, "• Click: Select vertex", Cathedral.Terminal.Utils.Colors.White, Cathedral.Terminal.Utils.Colors.Black);
            _terminal.Text(3, 13, "• M: Toggle debug markers", Cathedral.Terminal.Utils.Colors.White, Cathedral.Terminal.Utils.Colors.Black);
            _terminal.Text(3, 14, "• D: Cycle debug shaders", Cathedral.Terminal.Utils.Colors.White, Cathedral.Terminal.Utils.Colors.Black);
            _terminal.Text(3, 15, "• Space: Protagonist movement", Cathedral.Terminal.Utils.Colors.White, Cathedral.Terminal.Utils.Colors.Black);
            _terminal.Text(3, 16, "• ESC: Exit application", Cathedral.Terminal.Utils.Colors.White, Cathedral.Terminal.Utils.Colors.Black);
            
            // Draw status panel
            _terminal.DrawBox(40, 8, 38, 15, Cathedral.Terminal.Utils.BoxStyle.Single, 
                              Cathedral.Terminal.Utils.Colors.Blue, Cathedral.Terminal.Utils.Colors.Black);
            _terminal.Text(41, 9, "Status:", Cathedral.Terminal.Utils.Colors.Blue, Cathedral.Terminal.Utils.Colors.Black);
            _terminal.Text(41, 10, "Vertices: " + vertices.Count.ToString(), Cathedral.Terminal.Utils.Colors.White, Cathedral.Terminal.Utils.Colors.Black);
            _terminal.Text(41, 11, "Hovered: None", Cathedral.Terminal.Utils.Colors.White, Cathedral.Terminal.Utils.Colors.Black);
            _terminal.Text(41, 12, "Selected: None", Cathedral.Terminal.Utils.Colors.White, Cathedral.Terminal.Utils.Colors.Black);
            
            // Add window information
            _terminal.Text(41, 14, "Window Info:", Cathedral.Terminal.Utils.Colors.Blue, Cathedral.Terminal.Utils.Colors.Black);
            _terminal.Text(41, 15, $"Client: {ClientSize.X}x{ClientSize.Y}", Cathedral.Terminal.Utils.Colors.White, Cathedral.Terminal.Utils.Colors.Black);
            _terminal.Text(41, 16, $"Total: {Size.X}x{Size.Y}", Cathedral.Terminal.Utils.Colors.White, Cathedral.Terminal.Utils.Colors.Black);
            
            // Draw progress bar demo
            _terminal.Text(3, 20, "System Status:", Cathedral.Terminal.Utils.Colors.Yellow, Cathedral.Terminal.Utils.Colors.Black);
            _terminal.ProgressBar(3, 21, 30, 75.0f, Cathedral.Terminal.Utils.Colors.Green, Cathedral.Terminal.Utils.Colors.DarkGray, Cathedral.Terminal.Utils.Colors.Black);
            _terminal.Text(35, 21, "75%", Cathedral.Terminal.Utils.Colors.White, Cathedral.Terminal.Utils.Colors.Black);
            
            // Footer
            _terminal.CenteredText(23, "Terminal HUD is now active - hover and click to test interaction", 
                                  Cathedral.Terminal.Utils.Colors.Gray, Cathedral.Terminal.Utils.Colors.Black);
        }
        */
        
        // DEPRECATED: Old terminal event handlers - replaced by game-specific handlers
        /*
        private void OnTerminalCellClicked(int x, int y)
        {
            Console.WriteLine($"Terminal: Cell clicked at ({x}, {y})");
            // Example: Set a marker on the clicked cell
            if (_terminal != null)
            {
                _terminal.SetCell(x, y, '@', Cathedral.Terminal.Utils.Colors.Yellow, Cathedral.Terminal.Utils.Colors.Red);
                // Update click coordinates in status panel
                _terminal.Text(41, 13, "Clicked: " + $"({x},{y})".PadRight(15), Cathedral.Terminal.Utils.Colors.White, Cathedral.Terminal.Utils.Colors.Black);
            }
        }
        
        private void OnTerminalCellHovered(int x, int y)
        {
            // Show coordinates in top-left corner
            if (_terminal != null)
            {
                _terminal.Text(1, 1, $"Terminal: ({x:D2},{y:D2})", Cathedral.Terminal.Utils.Colors.Cyan, Cathedral.Terminal.Utils.Colors.Black);
            }
        }
        
        private void OnVertexHovered(int vertexIndex, OpenTK.Mathematics.Vector2 mousePos)
        {
            if (_terminal != null)
            {
                if (vertexIndex >= 0)
                {
                    _terminal.Text(41, 11, "Hovered: " + vertexIndex.ToString().PadRight(15), 
                                  Cathedral.Terminal.Utils.Colors.White, Cathedral.Terminal.Utils.Colors.Black);
                    _terminal.Text(1, 1, $"Sphere: Vertex {vertexIndex}", Cathedral.Terminal.Utils.Colors.Yellow, Cathedral.Terminal.Utils.Colors.Black);
                }
                else
                {
                    _terminal.Text(41, 11, "Hovered: None".PadRight(15), 
                                  Cathedral.Terminal.Utils.Colors.White, Cathedral.Terminal.Utils.Colors.Black);
                    _terminal.Text(1, 1, "Sphere: No vertex", Cathedral.Terminal.Utils.Colors.Gray, Cathedral.Terminal.Utils.Colors.Black);
                }
            }
        }
        
        private void OnVertexClicked(int vertexIndex, OpenTK.Mathematics.Vector2 mousePos)
        {
            if (_terminal != null)
            {
                _terminal.Text(41, 12, "Selected: " + vertexIndex.ToString().PadRight(15), 
                              Cathedral.Terminal.Utils.Colors.White, Cathedral.Terminal.Utils.Colors.Black);
                
                // Show vertex position information
                if (vertexIndex >= 0 && vertexIndex < vertices.Count)
                {
                    var pos = vertices[vertexIndex].Position;
                    _terminal.Text(41, 14, $"Pos: ({pos.X:F1},{pos.Y:F1},{pos.Z:F1})".PadRight(20), 
                                  Cathedral.Terminal.Utils.Colors.Cyan, Cathedral.Terminal.Utils.Colors.Black);
                }
            }
        }
        */
        
        #endregion

        private void SetupInstancedRendering()
        {
            vao = GL.GenVertexArray();
            GL.BindVertexArray(vao);

            // Quad (two triangles) in local quad space [-0.5, -0.5] .. [0.5, 0.5]
            float[] quadVerts = new float[] {
                -0.5f, -0.5f, 0f, 0f,
                 0.5f, -0.5f, 1f, 0f,
                 0.5f,  0.5f, 1f, 1f,
                -0.5f,  0.5f, 0f, 1f
            };
            vbo = GL.GenBuffer();
            GL.BindBuffer(BufferTarget.ArrayBuffer, vbo);
            GL.BufferData(BufferTarget.ArrayBuffer, quadVerts.Length * sizeof(float), quadVerts, BufferUsageHint.StaticDraw);

            // attrib 0: local pos.xy (vec2)
            GL.EnableVertexAttribArray(0);
            GL.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, 4 * sizeof(float), 0);

            // attrib 1: local uv (vec2)
            GL.EnableVertexAttribArray(1);
            GL.VertexAttribPointer(1, 2, VertexAttribPointerType.Float, false, 4 * sizeof(float), 2 * sizeof(float));

            // EBO
            uint[] quadIdx = new uint[] { 0, 1, 2, 2, 3, 0 };
            ebo = GL.GenBuffer();
            GL.BindBuffer(BufferTarget.ElementArrayBuffer, ebo);
            GL.BufferData(BufferTarget.ElementArrayBuffer, quadIdx.Length * sizeof(uint), quadIdx, BufferUsageHint.StaticDraw);

            // Instance buffer setup
            instanceVbo = GL.GenBuffer();
            GL.BindBuffer(BufferTarget.ArrayBuffer, instanceVbo);
            int maxInstances = vertices.Count;
            GL.BufferData(BufferTarget.ArrayBuffer, maxInstances * 18 * sizeof(float), IntPtr.Zero, BufferUsageHint.DynamicDraw);

            int attribIndex = 2;
            int stride = 18 * sizeof(float);

            // instancePos vec3
            GL.EnableVertexAttribArray(attribIndex);
            GL.VertexAttribPointer(attribIndex, 3, VertexAttribPointerType.Float, false, stride, 0);
            GL.VertexAttribDivisor(attribIndex, 1); attribIndex++;

            // right vec3
            GL.EnableVertexAttribArray(attribIndex);
            GL.VertexAttribPointer(attribIndex, 3, VertexAttribPointerType.Float, false, stride, 3 * sizeof(float));
            GL.VertexAttribDivisor(attribIndex, 1); attribIndex++;

            // up vec3
            GL.EnableVertexAttribArray(attribIndex);
            GL.VertexAttribPointer(attribIndex, 3, VertexAttribPointerType.Float, false, stride, 6 * sizeof(float));
            GL.VertexAttribDivisor(attribIndex, 1); attribIndex++;

            // size float
            GL.EnableVertexAttribArray(attribIndex);
            GL.VertexAttribPointer(attribIndex, 1, VertexAttribPointerType.Float, false, stride, 9 * sizeof(float));
            GL.VertexAttribDivisor(attribIndex, 1); attribIndex++;

            // uvRect vec4
            GL.EnableVertexAttribArray(attribIndex);
            GL.VertexAttribPointer(attribIndex, 4, VertexAttribPointerType.Float, false, stride, 10 * sizeof(float));
            GL.VertexAttribDivisor(attribIndex, 1); attribIndex++;

            // color vec4
            GL.EnableVertexAttribArray(attribIndex);
            GL.VertexAttribPointer(attribIndex, 4, VertexAttribPointerType.Float, false, stride, 14 * sizeof(float));
            GL.VertexAttribDivisor(attribIndex, 1); attribIndex++;

            GL.BindVertexArray(0);
        }
        
        private void SetupUIInstancedRendering()
        {
            uiVao = GL.GenVertexArray();
            GL.BindVertexArray(uiVao);

            // Reuse the same quad VBO and EBO
            GL.BindBuffer(BufferTarget.ArrayBuffer, vbo);
            
            // attrib 0: local pos.xy (vec2)
            GL.EnableVertexAttribArray(0);
            GL.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, 4 * sizeof(float), 0);

            // attrib 1: local uv (vec2)
            GL.EnableVertexAttribArray(1);
            GL.VertexAttribPointer(1, 2, VertexAttribPointerType.Float, false, 4 * sizeof(float), 2 * sizeof(float));

            // Bind the same EBO
            GL.BindBuffer(BufferTarget.ElementArrayBuffer, ebo);

            // Create separate instance buffer for UI elements
            uiInstanceVbo = GL.GenBuffer();
            GL.BindBuffer(BufferTarget.ArrayBuffer, uiInstanceVbo);
            int maxInstances = vertices.Count; // Worst case: all vertices are UI
            GL.BufferData(BufferTarget.ArrayBuffer, maxInstances * 18 * sizeof(float), IntPtr.Zero, BufferUsageHint.DynamicDraw);

            int attribIndex = 2;
            int stride = 18 * sizeof(float);

            // instancePos vec3
            GL.EnableVertexAttribArray(attribIndex);
            GL.VertexAttribPointer(attribIndex, 3, VertexAttribPointerType.Float, false, stride, 0);
            GL.VertexAttribDivisor(attribIndex, 1); attribIndex++;

            // right vec3
            GL.EnableVertexAttribArray(attribIndex);
            GL.VertexAttribPointer(attribIndex, 3, VertexAttribPointerType.Float, false, stride, 3 * sizeof(float));
            GL.VertexAttribDivisor(attribIndex, 1); attribIndex++;

            // up vec3
            GL.EnableVertexAttribArray(attribIndex);
            GL.VertexAttribPointer(attribIndex, 3, VertexAttribPointerType.Float, false, stride, 6 * sizeof(float));
            GL.VertexAttribDivisor(attribIndex, 1); attribIndex++;

            // size float
            GL.EnableVertexAttribArray(attribIndex);
            GL.VertexAttribPointer(attribIndex, 1, VertexAttribPointerType.Float, false, stride, 9 * sizeof(float));
            GL.VertexAttribDivisor(attribIndex, 1); attribIndex++;

            // uvRect vec4
            GL.EnableVertexAttribArray(attribIndex);
            GL.VertexAttribPointer(attribIndex, 4, VertexAttribPointerType.Float, false, stride, 10 * sizeof(float));
            GL.VertexAttribDivisor(attribIndex, 1); attribIndex++;

            // color vec4
            GL.EnableVertexAttribArray(attribIndex);
            GL.VertexAttribPointer(attribIndex, 4, VertexAttribPointerType.Float, false, stride, 14 * sizeof(float));
            GL.VertexAttribDivisor(attribIndex, 1); attribIndex++;

            GL.BindVertexArray(0);
        }

        protected override void OnRenderFrame(FrameEventArgs args)
        {
            base.OnRenderFrame(args);

            // Input -> camera control
            HandleInput(args);

            // Update timing for interface animations
            updateTimer += (float)args.Time;
            if (updateTimer >= Config.GlyphSphere.UpdateInterval)
            {
                UpdateRequested?.Invoke(updateTimer);
                updateTimer = 0.0f;
            }

            // Update debug info
            UpdateDebugInfo();

            // Update decorative sky/cloud animation
            _skyCloudRenderer?.Update((float)args.Time);

            // Decay any dither pulse fired by a game event since the last frame
            _postProcess.Update((float)args.Time);

            // Hold right mouse to magnify around the cursor. Purely a post-process remap
            // of the finished frame — the camera, hit-testing and game state never see it,
            // so it works in any mode without interacting with what is on screen.
            // MousePosition is client-relative and top-down; the texture's V runs bottom-up.
            if (ClientSize.X > 0 && ClientSize.Y > 0)
            {
                _postProcess.SetZoom(
                    !VirtualPointerOnly && MouseState.IsButtonDown(OpenTK.Windowing.GraphicsLibraryFramework.MouseButton.Right),
                    PointerPosition.X / ClientSize.X,
                    1.0f - PointerPosition.Y / ClientSize.Y);
            }

            // --hidden: everything above is the game's update and runs every frame; what follows only
            // draws, and nobody sees a hidden window's frames. A dozen hidden instances drawing every
            // frame (the test suite's pool) contend for the driver so badly that each one ran about
            // six times slower than alone, and the CLI's waits are counted in frames. So one frame in
            // HiddenDrawInterval is drawn — the draw path is still exercised, its errors still
            // surface — and the rest return here. Never while a recording is taking frames.
            if (Cathedral.Config.Debug.HiddenWindow && FrameSink == null
                && _hiddenFrames++ % HiddenDrawInterval != 0)
                return;

            // Update instances for dynamic color changes (hover highlighting). Only for a frame that
            // draws the world: nothing else reads them, and the narration, the menus over it and the
            // sky hide it for minutes at a time while a whole sphere of instances was refilled every
            // frame. The first frame that draws it again fills them before it does.
            if (WorldRenderEnabled) UpdateInstanceBuffer();

            // --record: the frame is resolved into the recorder's target instead of the window, so it
            // can be read back whether or not the window is ever shown. 0 (the window) otherwise.
            int outputFbo = FrameSink?.BeginFrame(ClientSize.X, ClientSize.Y) ?? 0;
            _postProcess.OutputFramebuffer = outputFbo;

            // Every frame, since a snapshot frame leaves its own viewport behind it.
            var surface = DrawSurface;
            GL.Viewport(0, 0, surface.X, surface.Y);

            // Redirect the whole frame into the post-process target (no-op when disabled)
            _postProcess.Begin(surface.X, surface.Y);

            // Clear
            GL.ClearColor(0f, 0f, 0f, 1f);
            GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);

            // Build view & proj (far clip extended for sky sphere)
            var view = GetViewMatrix();
            var proj = Matrix4.CreatePerspectiveFieldOfView(MathHelper.DegreesToRadians(60f), (float)ClientSize.X / ClientSize.Y, Config.GlyphSphere.NearClipPlane, Config.GlyphSphere.FarClipPlane);

            // Render sky stars first (behind everything)
            if (SkyRenderEnabled) _skyCloudRenderer?.RenderSky(view, proj);

            // The world and everything that belongs to it. Skipped whole while the sky is being
            // chosen from, and before a world exists at all — the backdrop sphere is opaque, so
            // leaving it in would show a blank ball where the stars should be.
            if (WorldRenderEnabled)
            {
                // Render background sphere (opaque backdrop, hides stars behind world)
                RenderBackgroundSphere(view, proj);

                // Render main sphere
                RenderGlyphSphere(view, proj);

                // Render cloud layer over the world (semi-transparent)
                _skyCloudRenderer?.RenderClouds(view, proj);
            }

            // Render debug markers if enabled
            if (debugShowMarkers)
            {
                RenderDebugMarkers(view, proj);
            }

            // Render terminal HUD overlay
            if (_terminal != null)
            {
                // No blanket darkening while a popup is up: the narration panel now greys
                // its own text (NarrativeController.Update -> DimContent), matching the
                // generation preview box. Multiplying on top of that would double-dim it.
                _terminal.Render(ClientSize);
            }
            
            // Render popup terminal on top of everything
            if (_popupTerminal != null)
            {
                _popupTerminal.Render(ClientSize);
            }

            // Final shader layer: resolve the offscreen frame to the window (no-op when disabled)
            _postProcess.End(surface.X, surface.Y);

            FrameSink?.EndFrame(ClientSize.X, ClientSize.Y);

            SwapBuffers();

            if (AfterFirstFrame is { } once)
            {
                AfterFirstFrame = null;
                once();
            }
        }

        /// <summary>
        /// Runs once, after the first frame has been presented — when the window is on screen and
        /// Windows has finished placing it. Restoring fullscreen at startup goes here: applied during
        /// load, before the window is shown, the borderless window landed at Windows' default
        /// position (96,96 on a 2560x1440 monitor) instead of the monitor's corner, hanging off the
        /// screen with the click area visibly out of step with the drawing until the next resize.
        /// </summary>
        public Action? AfterFirstFrame { get; set; }

        /// <summary>
        /// A standing request to turn the camera, in degrees per second, from something that is not
        /// the keyboard — the on-screen arrow pad holds one of these down while its arrow is pressed.
        ///
        /// <para>Applied here, in the render loop, rather than by the caller: the game's own update
        /// runs at 10 Hz, and a camera turned once per update crawls in visible six-degree steps
        /// while the frame behind it is drawn sixty times a second. The arrow keys have always been
        /// read here for exactly that reason, and the pad is meant to be the same control.</para>
        /// </summary>
        public float CameraTurnYawPerSecond   { get; set; }
        public float CameraTurnPitchPerSecond { get; set; }

        private void HandleInput(FrameEventArgs args)
        {
            // Let camera handle its input first
            bool cameraHandled = _camera.ProcessInput(KeyboardState, args);

            // Then whatever the arrow pad is asking for, at frame rate and in the same units.
            if (CameraTurnYawPerSecond != 0f || CameraTurnPitchPerSecond != 0f)
                _camera.Rotate(CameraTurnYawPerSecond   * (float)args.Time,
                               CameraTurnPitchPerSecond * (float)args.Time);

            // Development shortcuts — render debugging and live post-process tuning. Inert in a
            // shipped build (see Config.Debug.DeveloperKeys), where a stray D or F would otherwise
            // leave a player looking at a wireframe sphere with no idea how to undo it.
            //
            // The camera keys are deliberately OUTSIDE this block: they are the player's controls.
            if (Config.Debug.DeveloperKeys)
            {
                // Debug shader switching (D key)
                if (KeyboardState.IsKeyPressed(OpenTK.Windowing.GraphicsLibraryFramework.Keys.D))
                {
                    debugShaderMode = (debugShaderMode + 1) % 5;
                    string description = debugShaderMode switch
                    {
                        0 => "Normal rendering (texture + vertex colors)",
                        1 => "Vertex colors only (no texture masking)",
                        2 => "Texture only (white on black)",
                        3 => "Wireframe/Debug view",
                        4 => "Grayscale (luminosity-based grayscale)",
                        _ => "Unknown"
                    };
                    Console.WriteLine($"Debug shader mode: {debugShaderMode} - {description}");
                }

                // Debug markers toggle (M key)
                if (KeyboardState.IsKeyPressed(OpenTK.Windowing.GraphicsLibraryFramework.Keys.M))
                {
                    debugShowMarkers = !debugShowMarkers;
                    Console.WriteLine($"Debug markers: {(debugShowMarkers ? "ON" : "OFF")}");
                }

                // Final shader layer: F cycles the dither, G its palette depth, H its grain size
                if (KeyboardState.IsKeyPressed(OpenTK.Windowing.GraphicsLibraryFramework.Keys.F))
                {
                    Console.WriteLine($"Post-process: {_postProcess.CycleMode()}");
                }

                if (KeyboardState.IsKeyPressed(OpenTK.Windowing.GraphicsLibraryFramework.Keys.G))
                {
                    _postProcess.Levels = _postProcess.Levels switch
                    {
                        2 => 3, 3 => 4, 4 => 6, 6 => 8, 8 => 16, _ => 2
                    };
                    Console.WriteLine($"Post-process: {_postProcess.Describe()}");
                }

                if (KeyboardState.IsKeyPressed(OpenTK.Windowing.GraphicsLibraryFramework.Keys.H))
                {
                    _postProcess.PixelScale = _postProcess.PixelScale >= 4 ? 1 : _postProcess.PixelScale + 1;
                    Console.WriteLine($"Post-process: {_postProcess.Describe()}");
                }

                // J toggles the event pulses, for A/B-ing them against the resting dither
                if (KeyboardState.IsKeyPressed(OpenTK.Windowing.GraphicsLibraryFramework.Keys.J))
                {
                    _postProcess.PulsesEnabled = !_postProcess.PulsesEnabled;
                    Console.WriteLine($"Post-process: {_postProcess.Describe()}");
                }
            }

            // Center camera on protagonist (SPACE key)
            if (KeyboardState.IsKeyPressed(OpenTK.Windowing.GraphicsLibraryFramework.Keys.Space))
            {
                if (debugProtagonistVertex >= 0)
                {
                    CenterCameraOnGlyph(debugProtagonistVertex);
                    Console.WriteLine($"🎯 Camera re-centered on protagonist at vertex {debugProtagonistVertex} (Press SPACE anytime to re-focus)");
                }
                else
                {
                    Console.WriteLine("❌ No protagonist found - cannot center camera. Protagonist must be placed first.");
                }
            }
        }

        private void RenderBackgroundSphere(Matrix4 view, Matrix4 proj)
        {
            GL.UseProgram(backgroundProgram);
            var model = Matrix4.Identity;
            int bgViewLoc = GL.GetUniformLocation(backgroundProgram, "uView");
            int bgProjLoc = GL.GetUniformLocation(backgroundProgram, "uProj");
            int bgModelLoc = GL.GetUniformLocation(backgroundProgram, "uModel");
            GL.UniformMatrix4(bgViewLoc, false, ref view);
            GL.UniformMatrix4(bgProjLoc, false, ref proj);
            GL.UniformMatrix4(bgModelLoc, false, ref model);
            
            GL.BindVertexArray(backgroundVao);
            GL.DrawElements(PrimitiveType.Triangles, backgroundIndexCount, DrawElementsType.UnsignedInt, IntPtr.Zero);
            GL.BindVertexArray(0);
        }

        private void RenderGlyphSphere(Matrix4 view, Matrix4 proj)
        {
            // Select shader program based on debug mode and narration state
            int currentWorldProgram = debugShaderMode switch
            {
                0 => _isNarrationMode ? darkWorldProgram : worldProgram, // Use dark grayscale during narration
                1 => debugProgram1,     // vertex colors only
                2 => debugProgram2,     // texture only
                3 => debugProgram3,     // wireframe
                4 => debugProgram4,     // grayscale
                _ => _isNarrationMode ? darkWorldProgram : worldProgram
            };
            
            int currentUIProgram = debugShaderMode switch
            {
                0 => uiProgram,         // yellowscale for UI
                1 => debugProgram1,     // vertex colors only
                2 => debugProgram2,     // texture only
                3 => debugProgram3,     // wireframe
                4 => debugProgram4,     // grayscale
                _ => uiProgram
            };
            
            // First pass: Render world glyphs with grayscale shader
            if (worldInstanceCount > 0)
            {
                GL.UseProgram(currentWorldProgram);
                
                int viewLoc = GL.GetUniformLocation(currentWorldProgram, "uView");
                int projLoc = GL.GetUniformLocation(currentWorldProgram, "uProj");
                GL.UniformMatrix4(viewLoc, false, ref view);
                GL.UniformMatrix4(projLoc, false, ref proj);

                SetWorldGlyphUniforms(currentWorldProgram);

                int texLoc = GL.GetUniformLocation(currentWorldProgram, "uAtlas");
                if (texLoc >= 0)
                {
                    GL.ActiveTexture(TextureUnit.Texture0);
                    GL.BindTexture(TextureTarget.Texture2D, glyphTexture);
                    GL.Uniform1(texLoc, 0);
                }
                
                // Set darkening factor uniform if using dark world shader
                if (currentWorldProgram == darkWorldProgram)
                {
                    int darkeningLoc = GL.GetUniformLocation(currentWorldProgram, "uDarkeningFactor");
                    if (darkeningLoc >= 0)
                    {
                        GL.Uniform1(darkeningLoc, Cathedral.Config.GlyphSphere.NarrationWorldDarkeningFactor);
                    }
                }

                GL.BindVertexArray(vao);
                GL.DrawElementsInstanced(PrimitiveType.Triangles, 6, DrawElementsType.UnsignedInt, IntPtr.Zero, worldInstanceCount);
                GL.BindVertexArray(0);
            }
            
            // Second pass: Render UI glyphs with yellowscale shader
            if (uiInstanceCount > 0)
            {
                GL.UseProgram(currentUIProgram);
                
                int viewLoc = GL.GetUniformLocation(currentUIProgram, "uView");
                int projLoc = GL.GetUniformLocation(currentUIProgram, "uProj");
                GL.UniformMatrix4(viewLoc, false, ref view);
                GL.UniformMatrix4(projLoc, false, ref proj);

                SetWorldGlyphUniforms(currentUIProgram);

                int texLoc = GL.GetUniformLocation(currentUIProgram, "uAtlas");
                if (texLoc >= 0)
                {
                    GL.ActiveTexture(TextureUnit.Texture0);
                    GL.BindTexture(TextureTarget.Texture2D, glyphTexture);
                    GL.Uniform1(texLoc, 0);
                }

                GL.BindVertexArray(uiVao);
                GL.DrawElementsInstanced(PrimitiveType.Triangles, 6, DrawElementsType.UnsignedInt, IntPtr.Zero, uiInstanceCount);
                GL.BindVertexArray(0);
            }
        }

        protected override void OnMouseMove(MouseMoveEventArgs e)
        {
            base.OnMouseMove(e);
            if (VirtualPointerOnly) return;   // --record: only the injected pointer moves
            HandlePointerMove(MousePosition);
        }

        /// <summary>A pointer move, real or injected (<see cref="InjectPointerMove"/>).</summary>
        private void HandlePointerMove(OpenTK.Mathematics.Vector2 mouse)
        {
            
            // Update popup terminal position (only if not in fixed mode)
            if (_popupTerminal != null)
            {
                _popupTerminal.SetMousePosition(mouse);
            }
            
            // Handle terminal input first (HUD takes priority)
            if (_terminal != null)
            {
                _terminal.HandleMouseMove(mouse, ClientSize);
            }
            
            var (rayOrig, rayDir) = GetMouseRay(mouse);

            // Store debug info
            debugRayOrigin = rayOrig;
            debugRayDirection = rayDir;
            debugMousePos = mouse;

            // The sky is picked from instead of the world while a world is being chosen. Same rule
            // about the terminal owning the mouse: the confirmation box and the arrow pad are opaque
            // and take precedence over whatever moon is behind them.
            if (SkySelectionEnabled)
            {
                bool overTerminal = _terminal != null && _terminal.ConsumesMouseAt(mouse, ClientSize);
                int newMoon = overTerminal ? -1 : FindMoonAtScreen(mouse);
                if (newMoon != _hoveredMoon)
                {
                    _hoveredMoon = newMoon;
                    MoonHovered?.Invoke(newMoon);
                }
                return;
            }

            // Find hovered vertex (only if mouse is not over an opaque terminal cell
            // and world interactions are enabled). In WorldView the terminal stays
            // visible but most cells are transparent, so we use ConsumesMouseAt() to
            // let vertex hovers fire over those transparent areas.
            if (_worldInteractionsEnabled && (_terminal == null || !_terminal.ConsumesMouseAt(mouse, ClientSize)))
            {
                int newHover = FindVertexByMagentaRayIntersection(mouse);
                
                // Only use expensive screen-space search as fallback and limit frequency
                if (newHover == -1)
                {
                    newHover = FindClosestVertexInScreenSpace(mouse);
                }
                
                if (newHover != hoveredVertexIndex)
                {
                    hoveredVertexIndex = newHover;
                    
                    // Fire event for interface (including -1 for "no hover")
                    VertexHovered?.Invoke(newHover, mouse);
                }
            }
            else if (!_worldInteractionsEnabled && hoveredVertexIndex != -1)
            {
                // Clear hover state when interactions are disabled
                hoveredVertexIndex = -1;
                VertexHovered?.Invoke(-1, mouse);
            }
        }

        protected override void OnMouseDown(MouseButtonEventArgs e)
        {
            base.OnMouseDown(e);
            if (VirtualPointerOnly) return;   // --record: only the injected pointer presses
            HandlePointerDown(MousePosition, e.Button);
        }

        /// <summary>A button press, real or injected (<see cref="InjectPointerDown"/>).</summary>
        private void HandlePointerDown(OpenTK.Mathematics.Vector2 mouse, MouseButton button)
        {
            Console.WriteLine($"Mouse button pressed: {button}");
            
            // Check global click handlers first (for UI popups that extend outside terminal bounds)
            if (GlobalMouseClicked != null)
            {
                foreach (Func<OpenTK.Mathematics.Vector2, MouseButton, bool> handler in GlobalMouseClicked.GetInvocationList())
                {
                    if (handler(mouse, button))
                    {
                        Console.WriteLine("Global handler consumed mouse click");
                        return; // A global handler consumed the event
                    }
                }
            }
            
            // Handle terminal input (HUD takes priority)
            if (_terminal != null && _terminal.HandleMouseDown(mouse, ClientSize, button))
            {
                Console.WriteLine("Terminal handled mouse click");
                return; // Terminal handled the event
            }
            
            // While a world is being chosen there are no world vertices to hit — the sphere is not
            // even drawn — so the click asks the sky instead.
            if (button == OpenTK.Windowing.GraphicsLibraryFramework.MouseButton.Left
                && SkySelectionEnabled)
            {
                // -1 included: a press on bare sky is a real answer, and the screen reads it as
                // taking the choice back.
                int moon = FindMoonAtScreen(mouse);
                Console.WriteLine(moon >= 0
                    ? $"Sky selection: moon ordinal {moon} clicked"
                    : "Sky selection: clicked empty sky");
                MoonClicked?.Invoke(moon);
                return;
            }

            if (button == OpenTK.Windowing.GraphicsLibraryFramework.MouseButton.Left)
            {
                Console.WriteLine("Left mouse button detected - processing 3D interaction");
                Console.WriteLine($"Mouse position: {mouse}");

                // Use the same vertex detection method as hover detection
                int hitIdx = FindVertexByMagentaRayIntersection(mouse);
                
                if (hitIdx == -1)
                {
                    hitIdx = FindClosestVertexInScreenSpace(mouse);
                }
                
                Console.WriteLine($"Hit vertex index: {hitIdx}");
                if (hitIdx >= 0)
                {
                    Console.WriteLine($"Firing VertexClicked event for vertex {hitIdx}");
                    // Fire event for interface
                    VertexClicked?.Invoke(hitIdx, mouse);
                }
                else
                {
                    Console.WriteLine("No vertex hit");
                }
            }
        }

        protected override void OnMouseUp(MouseButtonEventArgs e)
        {
            base.OnMouseUp(e);
            if (VirtualPointerOnly) return;
            HandlePointerUp(e.Button);
        }

        /// <summary>A button release, real or injected (<see cref="InjectPointerUp"/>).</summary>
        private void HandlePointerUp(MouseButton button)
        {
            // Handle terminal input
            if (_terminal != null)
            {
                _terminal.HandleMouseUp(button);
            }
        }

        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            base.OnMouseWheel(e);
            if (VirtualPointerOnly) return;
            
            // Fire event for scroll handling
            MouseWheelScrolled?.Invoke(e.OffsetY);
        }

        // Mouse ray casting and vertex finding methods remain the same
        private int FindVertexByMagentaRayIntersection(OpenTK.Mathematics.Vector2 mousePos)
        {
            Vector3 mouseProjection = GetMouseProjectionOnScreen(mousePos);
            
            Vector3 cameraPos = _camera.GetCameraPosition();
            
            Vector3 rayOrigin = cameraPos;
            Vector3 rayDirection = Vector3.Normalize(mouseProjection - cameraPos);
            
            Vector3 sphereCenter = Vector3.Zero;
            float sphereRadius = Config.GlyphSphere.SphereRadius;
            
            Vector3 oc = rayOrigin - sphereCenter;
            float a = Vector3.Dot(rayDirection, rayDirection);
            float b = 2.0f * Vector3.Dot(oc, rayDirection);
            float c = Vector3.Dot(oc, oc) - sphereRadius * sphereRadius;
            
            float discriminant = b * b - 4 * a * c;
            
            if (discriminant < 0) return -1;
            
            float sqrtDiscriminant = MathF.Sqrt(discriminant);
            float t = (-b - sqrtDiscriminant) / (2.0f * a);
            
            if (t <= 0) return -1;
            
            Vector3 intersectionPoint = rayOrigin + rayDirection * t;
            
            float closestDist = float.MaxValue;
            int closestVertex = -1;
            
            for (int i = 0; i < vertices.Count; i++)
            {
                Vector3 vertexPos = vertices[i].Position;
                float dist = Vector3.Distance(intersectionPoint, vertexPos);
                
                float maxDist = WorldGlyphPickRadius;
                if (dist <= maxDist && dist < closestDist)
                {
                    closestDist = dist;
                    closestVertex = i;
                }
            }
            
            return closestVertex;
        }

        private int FindClosestVertexInScreenSpace(OpenTK.Mathematics.Vector2 mousePos)
        {
            var view = GetViewMatrix();
            var proj = Matrix4.CreatePerspectiveFieldOfView(MathHelper.DegreesToRadians(60f), (float)ClientSize.X / ClientSize.Y, Config.GlyphSphere.NearClipPlane, Config.GlyphSphere.FarClipPlane);
            var viewProj = view * proj;
            
            float bestDist = float.MaxValue;
            int best = -1;
            
            for (int i = 0; i < vertices.Count; i++)
            {
                var worldPos = new Vector4(vertices[i].Position, 1.0f);
                var clipPos = worldPos * viewProj;
                
                if (clipPos.W <= 0) continue;
                
                var ndc = new Vector3(clipPos.X / clipPos.W, clipPos.Y / clipPos.W, clipPos.Z / clipPos.W);
                
                if (ndc.X < -1 || ndc.X > 1 || ndc.Y < -1 || ndc.Y > 1) continue;
                
                var screenX = (ndc.X + 1.0f) * 0.5f * ClientSize.X;
                var screenY = (1.0f - ndc.Y) * 0.5f * ClientSize.Y;
                
                float dx = screenX - mousePos.X;
                float dy = screenY - mousePos.Y;
                float dist = dx * dx + dy * dy;
                
                if (dist < bestDist)
                {
                    bestDist = dist;
                    best = i;
                }
            }
            
            return (bestDist < 20 * 20) ? best : -1;
        }

        private int RayPickNearestVertex(Vector3 rayO, Vector3 rayD, float pickRadius)
        {
            float bestT = float.MaxValue;
            int best = -1;
            for (int i = 0; i < vertices.Count; i++)
            {
                var v = vertices[i].Position;
                Vector3 w = v - rayO;
                float proj = Vector3.Dot(w, rayD);
                if (proj < 0) continue;
                Vector3 closest = rayO + rayD * proj;
                float d2 = Vector3.DistanceSquared(closest, v);
                if (d2 < pickRadius * pickRadius && proj < bestT)
                {
                    bestT = proj;
                    best = i;
                }
            }
            return best;
        }

        private (Vector3 rayOrigin, Vector3 rayDirection) GetMouseRay(OpenTK.Mathematics.Vector2 mousePos)
        {
            // Use the Camera class method for mouse ray calculation
            var (rayOrigin, rayDirection) = _camera.GetMouseRay(new OpenTK.Mathematics.Vector2(mousePos.X, mousePos.Y), ClientSize.X, ClientSize.Y);
            return (rayOrigin, rayDirection);
        }

        // Legacy method for compatibility - TODO: Remove when all callers updated
        private (Vector3 rayOrigin, Vector3 rayDirection) GetMouseRay_Legacy(OpenTK.Mathematics.Vector2 mousePos)
        {
            float x = (2.0f * mousePos.X) / ClientSize.X - 1.0f;
            float y = 1.0f - (2.0f * mousePos.Y) / ClientSize.Y;
            
            Vector3 camDir = _camera.GetCameraDirection();
            Vector3 rayOrigin = _camera.GetCameraPosition();
            
            Vector3 up = Vector3.UnitY;
            Vector3 right = Vector3.Normalize(Vector3.Cross(camDir, up));
            Vector3 cameraUp = Vector3.Cross(right, camDir);
            
            float fovY = MathHelper.DegreesToRadians(60f);
            float aspect = (float)ClientSize.X / ClientSize.Y;
            
            float tanHalfFov = MathF.Tan(fovY / 2.0f);
            Vector3 rayDirection = Vector3.Normalize(
                camDir + 
                (right * x * tanHalfFov * aspect) + 
                (cameraUp * y * tanHalfFov)
            );
            
            return (rayOrigin, rayDirection);
        }

        // All sphere building, camera, and debug methods remain the same...
        // [Include all the remaining methods from the original file]

        private void BuildSphere(int subdivisions, int unused, float radius)
        {
            vertices.Clear();
            indices.Clear();

            BuildIcosphere(subdivisions, radius);

            // Initialize random from the master seed for consistent pathfinding noise
            int pathfindingSeed = GameRng.DerivedSeed("pathfinding-noise");
            var random = new Random(pathfindingSeed);

            // Initialize all vertices with default green dots and pathfinding noise
            for (int i = 0; i < vertices.Count; i++)
            {
                // Generate noise value between 0 and 1 for this vertex
                float noiseValue = (float)random.NextDouble();
                
                vertices[i] = new Vertex 
                { 
                    Position = vertices[i].Position,
                    GlyphIndex = 0,
                    GlyphChar = Config.GlyphSphere.DefaultGlyph,
                    Noise = noiseValue,
                    Color = new Vector4(0.0f, 1.0f, 0.0f, 1.0f), // Green color
                    Size = 1.0f // Default size
                };
            }

            instanceCount = vertices.Count;
            Console.WriteLine($"Generated {vertices.Count} vertices with pathfinding noise (seed: {pathfindingSeed})");
        }

        /// <summary>
        /// Builds the world sphere's vertices from <see cref="IcosphereGeometry"/>. The mesh itself
        /// lives there so that the background sphere and the headless world audits get the same one.
        /// </summary>
        private void BuildIcosphere(int subdivisions, float radius)
        {
            var (positions, triangles) = IcosphereGeometry.Build(subdivisions, radius);

            vertices.Clear();
            indices.Clear();

            foreach (var pos in positions)
            {
                vertices.Add(new Vertex { Position = pos, GlyphIndex = 0, GlyphChar = Config.GlyphSphere.DefaultGlyph, Noise = 0, Color = Vector4.One, Size = 1.0f });
            }

            indices.AddRange(triangles);
        }

        private void BuildBackgroundSphere(int subdivisions, int unused, float radius)
        {
            var backgroundVertices = new List<Vector3>();
            var backgroundIndices = new List<uint>();

            BuildIcosphereGeometry(subdivisions, radius, backgroundVertices, backgroundIndices);

            backgroundIndexCount = backgroundIndices.Count;

            backgroundVao = GL.GenVertexArray();
            backgroundVbo = GL.GenBuffer();
            backgroundEbo = GL.GenBuffer();

            GL.BindVertexArray(backgroundVao);

            GL.BindBuffer(BufferTarget.ArrayBuffer, backgroundVbo);
            GL.BufferData(BufferTarget.ArrayBuffer, backgroundVertices.Count * 3 * sizeof(float), backgroundVertices.ToArray(), BufferUsageHint.StaticDraw);
            GL.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, 3 * sizeof(float), 0);
            GL.EnableVertexAttribArray(0);

            GL.BindBuffer(BufferTarget.ElementArrayBuffer, backgroundEbo);
            GL.BufferData(BufferTarget.ElementArrayBuffer, backgroundIndices.Count * sizeof(uint), backgroundIndices.ToArray(), BufferUsageHint.StaticDraw);

            GL.BindVertexArray(0);
        }

        private void BuildIcosphereGeometry(int subdivisions, float radius, List<Vector3> outVertices, List<uint> outIndices)
        {
            var (positions, triangles) = IcosphereGeometry.Build(subdivisions, radius);
            outVertices.AddRange(positions);
            outIndices.AddRange(triangles);
        }

        private Matrix4 GetViewMatrix()
        {
            return _camera.GetViewMatrix();
        }

        private readonly List<(Vertex v, int index)> _worldInstanceVertices = new();
        private readonly List<(Vertex v, int index)> _uiInstanceVertices = new();
        private float[] _worldInstanceData = Array.Empty<float>();
        private float[] _uiInstanceData = Array.Empty<float>();

        /// <summary>A kept array of at least <paramref name="length"/> floats: only its first <paramref name="length"/> are filled and sent.</summary>
        private static float[] InstanceArray(ref float[] kept, int length)
        {
            if (kept.Length < length) kept = new float[length];
            return kept;
        }

        private void UpdateInstanceBuffer()
        {
            // The atlas's UVs depend on how many glyphs it holds, so it is brought up to date before
            // any instance reads them, and therefore before the frame binds its texture.
            if (_glyphAtlasStale) RebuildGlyphAtlas(currentGlyphSet);

            // Separate world and UI vertices. The lists and the arrays are kept from one frame to the
            // next: made afresh they were megabytes of garbage a frame for a sphere of 40,000 glyphs.
            var worldVertices = _worldInstanceVertices;
            var uiVertices = _uiInstanceVertices;
            worldVertices.Clear();
            uiVertices.Clear();
            
            for (int i = 0; i < vertices.Count; i++)
            {
                if (vertices[i].IsUIElement)
                    uiVertices.Add((vertices[i], i));
                else
                    worldVertices.Add((vertices[i], i));
            }
            
            worldInstanceCount = worldVertices.Count;
            uiInstanceCount = uiVertices.Count;
            
            // Fill world buffer
            if (worldInstanceCount > 0)
            {
                float[] worldData = InstanceArray(ref _worldInstanceData, worldInstanceCount * 18);
                for (int i = 0; i < worldInstanceCount; i++)
                {
                    var (v, vertexIndex) = worldVertices[i];
                    FillInstanceData(worldData, i, v, vertexIndex);
                }
                
                GL.BindBuffer(BufferTarget.ArrayBuffer, instanceVbo);
                GL.BufferSubData(BufferTarget.ArrayBuffer, IntPtr.Zero, worldInstanceCount * 18 * sizeof(float), worldData);
            }
            
            // Fill UI buffer
            if (uiInstanceCount > 0)
            {
                float[] uiData = InstanceArray(ref _uiInstanceData, uiInstanceCount * 18);
                for (int i = 0; i < uiInstanceCount; i++)
                {
                    var (v, vertexIndex) = uiVertices[i];
                    FillInstanceData(uiData, i, v, vertexIndex);
                }
                
                GL.BindBuffer(BufferTarget.ArrayBuffer, uiInstanceVbo);
                GL.BufferSubData(BufferTarget.ArrayBuffer, IntPtr.Zero, uiInstanceCount * 18 * sizeof(float), uiData);
            }
            
            GL.BindBuffer(BufferTarget.ArrayBuffer, 0);
        }
        
        private void FillInstanceData(float[] data, int instanceIdx, Vertex v, int vertexIndex)
        {
            var normal = Vector3.Normalize(v.Position);
            Vector3 pole = Vector3.UnitY;
            var poleProj = pole - normal * Vector3.Dot(pole, normal);
            if (poleProj.LengthSquared < 1e-6f)
                poleProj = Vector3.Cross(normal, Vector3.UnitX);
            poleProj = Vector3.Normalize(poleProj);
            var right = Vector3.Normalize(Vector3.Cross(poleProj, normal));
            var up = poleProj;
            float size = Config.GlyphSphere.QuadSize * v.Size;

            var gi = glyphInfos[v.GlyphIndex];
            var uvx = gi.UvX; var uvy = gi.UvY; var uvw = gi.UvW; var uvh = gi.UvH;

            Vector4 col = v.Color;
            if (vertexIndex == hoveredVertexIndex)
            {
                col = new Vector4(1.0f, 0.0f, 0.0f, 1.0f);
            }

            int baseIdx = instanceIdx * 18;
            data[baseIdx + 0] = v.Position.X; data[baseIdx + 1] = v.Position.Y; data[baseIdx + 2] = v.Position.Z;
            data[baseIdx + 3] = right.X; data[baseIdx + 4] = right.Y; data[baseIdx + 5] = right.Z;
            data[baseIdx + 6] = up.X; data[baseIdx + 7] = up.Y; data[baseIdx + 8] = up.Z;
            data[baseIdx + 9] = size;
            data[baseIdx + 10] = uvx; data[baseIdx + 11] = uvy; data[baseIdx + 12] = uvw; data[baseIdx + 13] = uvh;
            data[baseIdx + 14] = col.X; data[baseIdx + 15] = col.Y; data[baseIdx + 16] = col.Z; data[baseIdx + 17] = col.W;
        }

        private GlyphInfo[] BuildGlyphAtlas(string glyphs, int cellSize, int fontPxSize, out Image<Rgba32> atlas)
        {
            int cols = glyphs.Length;
            int rows = 1;
            int atlasW = cols * cellSize;
            int atlasH = rows * cellSize;
            
            atlas = new Image<Rgba32>(atlasW, atlasH, Color.Transparent);

            Font font;
            Font? fallbackFont = null;
            var coll = new FontCollection();
            
            // Load main font
            try
            {
                string fontPath = Config.Terminal.FontPath;
                if (System.IO.File.Exists(fontPath))
                {
                    var fam = coll.Add(fontPath);
                    font = fam.CreateFont(fontPxSize, FontStyle.Regular);
                }
                else
                {
                    throw new FileNotFoundException($"Required font not found: {fontPath}");
                }
            }
            catch
            {
                font = SystemFonts.CreateFont("Consolas", fontPxSize, FontStyle.Regular);
            }
            
            // Load fallback font
            try
            {
                string fallbackFontPath = Config.Terminal.FallbackFontPath;
                if (System.IO.File.Exists(fallbackFontPath))
                {
                    var fallbackFam = coll.Add(fallbackFontPath);
                    fallbackFont = fallbackFam.CreateFont(fontPxSize, FontStyle.Regular);
                }
            }
            catch
            {
                // Fallback font is optional, continue without it
            }

            var infos = new GlyphInfo[glyphs.Length];
            for (int i = 0; i < glyphs.Length; i++)
            {
                int cx = i % cols;
                int cy = i / cols;
                char glyphChar = glyphs[i];
                var glyph = glyphChar.ToString();
                int x = cx * cellSize;
                int y = cy * cellSize;
                
                // The font that has the glyph draws it; the fallback list is only a preference.
                Font fontToUse = Cathedral.Terminal.GlyphFonts.Choose(glyphChar, font, fallbackFont);

                // Emboldening, the rastered half of a world-weight step. Zero at the shipped
                // weight, so this draws exactly what it always did until the player asks for
                // more. Scaled off the font actually in use, like the terminal's pen.
                float strokeWidth = fontToUse.Size * Config.GlyphSphere.WorldGlyphStrokeFactor;

                atlas.Mutate(ctx =>
                {
                    var textOptions = new RichTextOptions(fontToUse)
                    {
                        Origin = new PointF(x + cellSize / 2f, y + cellSize / 2f),
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    if (strokeWidth > 0f)
                        ctx.DrawText(textOptions, glyph, Brushes.Solid(Color.White), Pens.Solid(Color.White, strokeWidth));
                    else
                        ctx.DrawText(textOptions, glyph, Color.White);
                });

                infos[i] = new GlyphInfo
                {
                    Glyph = glyphs[i],
                    UvX = (float)x / atlasW,
                    UvY = (float)y / atlasH,
                    UvW = (float)cellSize / atlasW,
                    UvH = (float)cellSize / atlasH
                };
            }

            return infos;
        }

        private int LoadTexture(Image<Rgba32> img)
        {
            int tex = GL.GenTexture();
            GL.BindTexture(TextureTarget.Texture2D, tex);

            img.Mutate(x => x.Flip(FlipMode.Vertical));
            var pixels = new Rgba32[img.Width * img.Height];
            img.CopyPixelDataTo(pixels);

            GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgba, img.Width, img.Height, 0, PixelFormat.Rgba, PixelType.UnsignedByte, pixels);
            
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Nearest);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Nearest);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.ClampToEdge);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.ClampToEdge);
            
            return tex;
        }

        private int CreateProgram(string vsSrc, string fsSrc)
        {
            int vs = GL.CreateShader(ShaderType.VertexShader);
            GL.ShaderSource(vs, vsSrc);
            GL.CompileShader(vs);
            GL.GetShader(vs, ShaderParameter.CompileStatus, out int status);
            if (status == 0) throw new Exception("VS compile: " + GL.GetShaderInfoLog(vs));

            int fs = GL.CreateShader(ShaderType.FragmentShader);
            GL.ShaderSource(fs, fsSrc);
            GL.CompileShader(fs);
            GL.GetShader(fs, ShaderParameter.CompileStatus, out status);
            if (status == 0) throw new Exception("FS compile: " + GL.GetShaderInfoLog(fs));

            int prog = GL.CreateProgram();
            GL.AttachShader(prog, vs);
            GL.AttachShader(prog, fs);
            GL.LinkProgram(prog);
            GL.GetProgram(prog, GetProgramParameterName.LinkStatus, out status);
            if (status == 0) throw new Exception("Linker: " + GL.GetProgramInfoLog(prog));

            GL.DeleteShader(vs);
            GL.DeleteShader(fs);
            return prog;
        }

        protected override void OnResize(ResizeEventArgs e)
        {
            base.OnResize(e);
            GL.Viewport(0, 0, FramebufferSize.X, FramebufferSize.Y);
            UpdateProjection();

            // Force terminal to recalculate its layout immediately
            if (_terminal != null)
            {
                _terminal.ForceRefresh();
            }
            
            // Log window info on resize
            Console.WriteLine($"Window resized - Client: {ClientSize}, Framebuffer: {FramebufferSize}, Total: {Size}");
        }

        /// <summary>
        /// A scaled Wayland or macOS display hands the window more pixels than its size in screen
        /// units: at 200%, a 1200x900 window draws into 2400x1800. Only the viewport and the
        /// post-process target are in pixels; the projections, the terminal layout and the mouse
        /// stay in ClientSize units, which map onto the whole surface through NDC. Windows reports
        /// the two as equal, so nothing there changes.
        /// </summary>
        private Vector2i DrawSurface => FrameSink != null ? ClientSize : FramebufferSize;

        protected override void OnFramebufferResize(FramebufferResizeEventArgs e)
        {
            base.OnFramebufferResize(e);
            GL.Viewport(0, 0, e.Width, e.Height);
            Console.WriteLine($"Framebuffer resized - {e.Width}x{e.Height} (client {ClientSize})");
        }

        private void UpdateProjection()
        {
            // Implementation if needed
        }

        // Debug methods and other utilities...
        private void SetupDebugRendering()
        {
            debugVao = GL.GenVertexArray();
            debugVbo = GL.GenBuffer();
            
            GL.BindVertexArray(debugVao);
            GL.BindBuffer(BufferTarget.ArrayBuffer, debugVbo);
            
            GL.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, 6 * sizeof(float), 0);
            GL.EnableVertexAttribArray(0);
            GL.VertexAttribPointer(1, 3, VertexAttribPointerType.Float, false, 6 * sizeof(float), 3 * sizeof(float));
            GL.EnableVertexAttribArray(1);
            
            GL.BindVertexArray(0);
        }

        private void UpdateDebugInfo()
        {
            debugCameraPos = _camera.GetCameraPosition();

            if (debugRayDirection != Vector3.Zero)
            {
                Vector3 oc = debugRayOrigin;
                float a = Vector3.Dot(debugRayDirection, debugRayDirection);
                float b = 2.0f * Vector3.Dot(oc, debugRayDirection);
                float c = Vector3.Dot(oc, oc) - Config.GlyphSphere.SphereRadius * Config.GlyphSphere.SphereRadius;
                
                float discriminant = b * b - 4 * a * c;
                if (discriminant >= 0)
                {
                    float t1 = (-b - MathF.Sqrt(discriminant)) / (2.0f * a);
                    float t2 = (-b + MathF.Sqrt(discriminant)) / (2.0f * a);
                    float t = (t1 > 0) ? t1 : t2;
                    if (t > 0)
                    {
                        debugIntersectionPoint = debugRayOrigin + debugRayDirection * t;
                    }
                }
            }
        }

        private void RenderDebugMarkers(Matrix4 view, Matrix4 proj)
        {
            GL.UseProgram(debugProgram);
            
            int viewLoc = GL.GetUniformLocation(debugProgram, "uView");
            int projLoc = GL.GetUniformLocation(debugProgram, "uProj");
            GL.UniformMatrix4(viewLoc, false, ref view);
            GL.UniformMatrix4(projLoc, false, ref proj);
            
            debugVertices.Clear();
            debugColors.Clear();
            
            AddScreenCanvasGrid();
            
            // Add camera-to-protagonist debug ray every frame
            if (debugProtagonistVertex >= 0)
            {
                AddDebugCameraToProtagonistRay(debugProtagonistVertex);
            }
            
            if (debugMousePos != OpenTK.Mathematics.Vector2.Zero)
            {
                Vector3 mouseProjection = GetMouseProjectionOnScreen(debugMousePos);
                debugVertices.Add(mouseProjection);
                debugColors.Add(new Vector3(1, 0, 0));
                
                AddMouseOrthogonalRay(mouseProjection);
                AddSphereIntersectionMarker(mouseProjection);
                AddCameraToMouseRay(mouseProjection);
                AddMagentaRaySphereIntersection(mouseProjection);
            }
            
            if (debugVertices.Count > 0)
            {
                float[] data = new float[debugVertices.Count * 6];
                for (int i = 0; i < debugVertices.Count; i++)
                {
                    data[i * 6 + 0] = debugVertices[i].X;
                    data[i * 6 + 1] = debugVertices[i].Y;
                    data[i * 6 + 2] = debugVertices[i].Z;
                    data[i * 6 + 3] = debugColors[i].X;
                    data[i * 6 + 4] = debugColors[i].Y;
                    data[i * 6 + 5] = debugColors[i].Z;
                }
                
                GL.BindVertexArray(debugVao);
                GL.BindBuffer(BufferTarget.ArrayBuffer, debugVbo);
                GL.BufferData(BufferTarget.ArrayBuffer, data.Length * sizeof(float), data, BufferUsageHint.DynamicDraw);
                
                GL.PointSize(10.0f);
                GL.DrawArrays(PrimitiveType.Points, 0, debugVertices.Count);
                GL.DrawArrays(PrimitiveType.Lines, 0, debugVertices.Count);
                
                GL.BindVertexArray(0);
            }
        }

        private Vector3 GetMouseProjectionOnScreen(OpenTK.Mathematics.Vector2 mousePos)
        {
            // MousePosition is already client-relative in OpenTK 4.x, no offset needed
            float x = (2.0f * mousePos.X) / ClientSize.X - 1.0f;
            float y = 1.0f - (2.0f * mousePos.Y) / ClientSize.Y;
            
            Vector3 camDir = _camera.GetCameraDirection();
            Vector3 cameraPos = _camera.GetCameraPosition();
            
            Vector3 up = Vector3.UnitY;
            Vector3 right = Vector3.Normalize(Vector3.Cross(camDir, up));
            Vector3 cameraUp = Vector3.Cross(right, camDir);
            
            float fovY = MathHelper.DegreesToRadians(60f);
            float aspect = (float)ClientSize.X / ClientSize.Y;
            float nearDist = 1.0f;
            
            float tanHalfFov = MathF.Tan(fovY / 2.0f);
            float screenHeight = 2.0f * tanHalfFov * nearDist;
            float screenWidth = screenHeight * aspect;
            
            Vector3 screenCenter = cameraPos + camDir * nearDist;
            
            Vector3 mouseOnScreen = screenCenter + 
                (right * x * screenWidth * 0.5f) + 
                (cameraUp * y * screenHeight * 0.5f);
            
            return mouseOnScreen;
        }

        // Debug visualization methods
        private void AddScreenCanvasGrid()
        {
            // Get camera properties
            Vector3 camDir = _camera.GetCameraDirection();
            Vector3 cameraPos = _camera.GetCameraPosition();
            
            // Calculate camera basis vectors
            Vector3 up = Vector3.UnitY;
            Vector3 right = Vector3.Normalize(Vector3.Cross(camDir, up));
            Vector3 cameraUp = Vector3.Cross(right, camDir);
            
            // Screen parameters
            float fovY = MathHelper.DegreesToRadians(60f);
            float aspect = (float)ClientSize.X / ClientSize.Y;
            float nearDist = 1.0f; // Distance from camera where we draw the screen
            
            float tanHalfFov = MathF.Tan(fovY / 2.0f);
            float screenHeight = 2.0f * tanHalfFov * nearDist;
            float screenWidth = screenHeight * aspect;
            
            // Screen center position
            Vector3 screenCenter = cameraPos + camDir * nearDist;
            
            // Screen corners
            Vector3 topLeft = screenCenter + (-right * screenWidth * 0.5f) + (cameraUp * screenHeight * 0.5f);
            Vector3 topRight = screenCenter + (right * screenWidth * 0.5f) + (cameraUp * screenHeight * 0.5f);
            Vector3 bottomLeft = screenCenter + (-right * screenWidth * 0.5f) + (cameraUp * -screenHeight * 0.5f);
            Vector3 bottomRight = screenCenter + (right * screenWidth * 0.5f) + (cameraUp * -screenHeight * 0.5f);
            
            // Draw screen border (white)
            Vector3 gridColor = new Vector3(1, 1, 1); // White
            AddDebugLine(topLeft, topRight, gridColor);
            AddDebugLine(topRight, bottomRight, gridColor);
            AddDebugLine(bottomRight, bottomLeft, gridColor);
            AddDebugLine(bottomLeft, topLeft, gridColor);
            
            // Draw grid lines
            int gridLines = 10;
            
            // Vertical lines
            for (int i = 1; i < gridLines; i++)
            {
                float t = (float)i / gridLines;
                Vector3 top = Vector3.Lerp(topLeft, topRight, t);
                Vector3 bottom = Vector3.Lerp(bottomLeft, bottomRight, t);
                AddDebugLine(top, bottom, gridColor * 0.5f); // Dimmed white
            }
            
            // Horizontal lines  
            for (int i = 1; i < gridLines; i++)
            {
                float t = (float)i / gridLines;
                Vector3 leftPoint = Vector3.Lerp(topLeft, bottomLeft, t);
                Vector3 rightPoint = Vector3.Lerp(topRight, bottomRight, t);
                AddDebugLine(leftPoint, rightPoint, gridColor * 0.5f); // Dimmed white
            }
            
            // Draw center cross (brighter white)
            Vector3 centerH1 = screenCenter + (-right * screenWidth * 0.1f);
            Vector3 centerH2 = screenCenter + (right * screenWidth * 0.1f);
            Vector3 centerV1 = screenCenter + (cameraUp * screenHeight * 0.1f);
            Vector3 centerV2 = screenCenter + (cameraUp * -screenHeight * 0.1f);
            AddDebugLine(centerH1, centerH2, gridColor);
            AddDebugLine(centerV1, centerV2, gridColor);
        }

        private void AddMouseOrthogonalRay(Vector3 mouseProjection)
        {
            // Get camera properties to calculate the screen normal
            Vector3 camDir = _camera.GetCameraDirection();
            Vector3 cameraPos = _camera.GetCameraPosition();
            
            // Calculate camera basis vectors to get screen normal
            Vector3 up = Vector3.UnitY;
            Vector3 right = Vector3.Normalize(Vector3.Cross(camDir, up));
            Vector3 cameraUp = Vector3.Cross(right, camDir);
            
            // Calculate the screen normal (perpendicular to the screen grid)
            Vector3 screenNormal = Vector3.Normalize(Vector3.Cross(right, cameraUp));
            
            // Make sure the normal points away from the camera (toward the scene)
            if (Vector3.Dot(screenNormal, camDir) < 0)
            {
                screenNormal = -screenNormal;
            }
            
            Vector3 rayDirection = screenNormal;
            
            // Create a ray extending both directions from the mouse projection point
            float rayLength = 100.0f; // Increased length to make it more visible
            Vector3 rayStart = mouseProjection - rayDirection * rayLength;
            Vector3 rayEnd = mouseProjection + rayDirection * rayLength;
            
            // Add the orthogonal ray as a cyan line
            AddDebugLine(rayStart, rayEnd, new Vector3(0, 1, 1)); // Cyan color
            
            // Optional: Add small markers at the endpoints to show the full extent
            debugVertices.Add(rayStart);
            debugColors.Add(new Vector3(0, 0.5f, 0.5f)); // Dark cyan dot at start
            debugVertices.Add(rayEnd);
            debugColors.Add(new Vector3(0, 0.5f, 0.5f)); // Dark cyan dot at end
        }

        private void AddSphereIntersectionMarker(Vector3 mouseProjection)
        {
            // Get camera properties for the ray direction
            Vector3 camDir = _camera.GetCameraDirection();
            Vector3 cameraPos = _camera.GetCameraPosition();
            
            // Calculate camera basis vectors to get screen normal
            Vector3 up = Vector3.UnitY;
            Vector3 right = Vector3.Normalize(Vector3.Cross(camDir, up));
            Vector3 cameraUp = Vector3.Cross(right, camDir);
            
            // Calculate the screen normal (same as in AddMouseOrthogonalRay)
            Vector3 screenNormal = Vector3.Normalize(Vector3.Cross(right, cameraUp));
            if (Vector3.Dot(screenNormal, camDir) < 0)
            {
                screenNormal = -screenNormal;
            }
            
            // The orthogonal ray starts from the mouse projection and goes in screen normal direction
            Vector3 rayOrigin = mouseProjection;
            Vector3 rayDirection = screenNormal;
            
            // Calculate ray-sphere intersection
            Vector3 sphereCenter = Vector3.Zero;
            float sphereRadius = Config.GlyphSphere.SphereRadius;
            
            // Ray-sphere intersection math
            Vector3 oc = rayOrigin - sphereCenter;
            float a = Vector3.Dot(rayDirection, rayDirection);
            float b = 2.0f * Vector3.Dot(oc, rayDirection);
            float c = Vector3.Dot(oc, oc) - sphereRadius * sphereRadius;
            
            float discriminant = b * b - 4 * a * c;
            
            if (discriminant >= 0)
            {
                // Calculate both intersection points
                float sqrtDiscriminant = MathF.Sqrt(discriminant);
                float t1 = (-b - sqrtDiscriminant) / (2.0f * a);
                float t2 = (-b + sqrtDiscriminant) / (2.0f * a);
                
                // Add markers for both intersection points (entry and exit)
                if (t1 > 0) // Only show if intersection is in front of ray origin
                {
                    Vector3 intersection1 = rayOrigin + rayDirection * t1;
                    debugVertices.Add(intersection1);
                    debugColors.Add(new Vector3(0, 1, 1)); // Cyan marker for sphere intersection (was yellow)
                }
                
                // Note: Only showing the first (closest) intersection to avoid unwanted line artifacts
            }
        }

        private void AddCameraToMouseRay(Vector3 mouseProjection)
        {
            // Get main camera position
            Vector3 cameraPos = _camera.GetCameraPosition();
            
            // Calculate ray direction from camera to mouse projection
            Vector3 rayDirection = Vector3.Normalize(mouseProjection - cameraPos);
            
            // Extend the ray in both directions
            float rayLength = 100.0f; // Same length as orthogonal ray
            Vector3 rayStart = cameraPos - rayDirection * rayLength;
            Vector3 rayEnd = mouseProjection + rayDirection * rayLength;
            
            // Add extended magenta ray
            AddDebugLine(rayStart, rayEnd, new Vector3(1, 0, 1)); // Magenta color
            
            // Add markers at key points
            debugVertices.Add(cameraPos);
            debugColors.Add(new Vector3(0.8f, 0, 0.8f)); // Dark magenta marker for camera position
            
            debugVertices.Add(rayStart);
            debugColors.Add(new Vector3(0.5f, 0, 0.5f)); // Dark magenta dot at ray start
            
            debugVertices.Add(rayEnd);
            debugColors.Add(new Vector3(0.5f, 0, 0.5f)); // Dark magenta dot at ray end
        }

        private void AddMagentaRaySphereIntersection(Vector3 mouseProjection)
        {
            // Get main camera position
            Vector3 cameraPos = _camera.GetCameraPosition();
            
            // Calculate ray from camera through mouse projection
            Vector3 rayOrigin = cameraPos;
            Vector3 rayDirection = Vector3.Normalize(mouseProjection - cameraPos);
            
            // Calculate ray-sphere intersection
            Vector3 sphereCenter = Vector3.Zero;
            float sphereRadius = Config.GlyphSphere.SphereRadius;
            
            // Ray-sphere intersection math
            Vector3 oc = rayOrigin - sphereCenter;
            float a = Vector3.Dot(rayDirection, rayDirection);
            float b = 2.0f * Vector3.Dot(oc, rayDirection);
            float c = Vector3.Dot(oc, oc) - sphereRadius * sphereRadius;
            
            float discriminant = b * b - 4 * a * c;
            
            if (discriminant >= 0)
            {
                // Calculate the closest intersection point (entry point)
                float sqrtDiscriminant = MathF.Sqrt(discriminant);
                float t1 = (-b - sqrtDiscriminant) / (2.0f * a);
                
                if (t1 > 0) // Only show if intersection is in front of camera
                {
                    Vector3 intersection = rayOrigin + rayDirection * t1;
                    debugVertices.Add(intersection);
                    debugColors.Add(new Vector3(0, 1, 0)); // Green marker for magenta ray intersection
                }
            }
        }

        private void AddDebugLine(Vector3 start, Vector3 end, Vector3 color)
        {
            debugVertices.Add(start);
            debugColors.Add(color);
            debugVertices.Add(end);
            debugColors.Add(color);
        }

        private void AddDebugCross(Vector3 center, float size, Vector3 color)
        {
            Vector3 right = Vector3.UnitX * size;
            Vector3 up = Vector3.UnitY * size;
            Vector3 forward = Vector3.UnitZ * size;
            
            // X axis
            debugVertices.Add(center - right);
            debugColors.Add(color);
            debugVertices.Add(center + right);
            debugColors.Add(color);
            
            // Y axis
            debugVertices.Add(center - up);
            debugColors.Add(color);
            debugVertices.Add(center + up);
            debugColors.Add(color);
            
            // Z axis
            debugVertices.Add(center - forward);
            debugColors.Add(color);
            debugVertices.Add(center + forward);
            debugColors.Add(color);
        }

        // Vertex and GlyphInfo structures
        private class Vertex
        {
            public Vector3 Position;
            public int GlyphIndex;
            public char GlyphChar;
            public float Noise;
            public Vector4 Color;
            public float Size; // Size factor from BiomeType/LocationType
            public bool IsUIElement; // True for UI elements (protagonist, waypoints, etc.)
        }

        private struct GlyphInfo
        {
            public char Glyph;
            public float UvX, UvY, UvW, UvH;
        }

        // Shader sources
        private readonly string vertexShaderSrc = $@"
#version 330 core
layout(location = 0) in vec2 aLocalPos;
layout(location = 1) in vec2 aLocalUV;
layout(location = 2) in vec3 iPos;
layout(location = 3) in vec3 iRight;
layout(location = 4) in vec3 iUp;
layout(location = 5) in float iSize;
layout(location = 6) in vec4 iUvRect;
layout(location = 7) in vec4 iColor;

uniform mat4 uView;
uniform mat4 uProj;
uniform float uGlyphScale;   // Config.GlyphSphere.WorldGlyphScale, the world SIZE row

out vec2 vUv;
out vec4 vColor;

void main()
{{
    vec3 worldPos = iPos + (iRight * aLocalPos.x + iUp * aLocalPos.y) * iSize * {Config.GlyphSphere.VertexShaderSizeMultiplier} * uGlyphScale;
    gl_Position = uProj * uView * vec4(worldPos, 1.0);
    vUv = vec2(iUvRect.x + aLocalUV.x * iUvRect.z, iUvRect.y + aLocalUV.y * iUvRect.w);
    vColor = iColor;
}}";

        private readonly string fragmentShaderSrc = @"
#version 330 core
in vec2 vUv;
in vec4 vColor;
out vec4 FragColor;

uniform sampler2D uAtlas;
uniform float uGlyphCutoff;   // Config.GlyphSphere.WorldGlyphCutoff, the world WEIGHT row

void main()
{
    vec4 texSample = texture(uAtlas, vUv);
    float luminance = dot(texSample.rgb, vec3(0.299, 0.587, 0.114));
    
    if (luminance > uGlyphCutoff) {
        FragColor = vec4(vColor.rgb, 1.0);
    } else {
        discard;
    }
}";

        private readonly string debugFragmentSrc1 = @"
#version 330 core
in vec2 vUv;
in vec4 vColor;
out vec4 FragColor;
uniform sampler2D uAtlas;
uniform float uGlyphCutoff;   // Config.GlyphSphere.WorldGlyphCutoff, the world WEIGHT row
void main() { FragColor = vColor; }";

        private readonly string debugFragmentSrc2 = @"
#version 330 core
in vec2 vUv;
in vec4 vColor;
out vec4 FragColor;
uniform sampler2D uAtlas;
uniform float uGlyphCutoff;   // Config.GlyphSphere.WorldGlyphCutoff, the world WEIGHT row
void main() {
    vec4 texSample = texture(uAtlas, vUv);
    float luminance = dot(texSample.rgb, vec3(0.299, 0.587, 0.114));
    if (luminance > uGlyphCutoff) { FragColor = vec4(1.0, 1.0, 1.0, 1.0); } else { discard; }
}";

        private readonly string debugFragmentSrc3 = @"
#version 330 core
in vec2 vUv;
in vec4 vColor;
out vec4 FragColor;
uniform sampler2D uAtlas;
uniform float uGlyphCutoff;   // Config.GlyphSphere.WorldGlyphCutoff, the world WEIGHT row
void main() {
    vec4 texSample = texture(uAtlas, vUv);
    float luminance = dot(texSample.rgb, vec3(0.299, 0.587, 0.114));
    vec2 grid = abs(fract(vUv * 10.0) - 0.5);
    float line = smoothstep(0.0, 0.05, min(grid.x, grid.y));
    if (luminance > uGlyphCutoff) { FragColor = vec4(mix(vec3(1.0, 0.0, 0.0), vColor.rgb, line), 1.0); } else { discard; }
}";

        private readonly string debugFragmentSrc4 = @"
#version 330 core
in vec2 vUv;
in vec4 vColor;
out vec4 FragColor;
uniform sampler2D uAtlas;
uniform float uGlyphCutoff;   // Config.GlyphSphere.WorldGlyphCutoff, the world WEIGHT row
void main() {
    vec4 texSample = texture(uAtlas, vUv);
    float texLuminance = dot(texSample.rgb, vec3(0.299, 0.587, 0.114));
    
    if (texLuminance > uGlyphCutoff) {
        // Compute luminosity of the original vertex color
        float colorLuminance = dot(vColor.rgb, vec3(0.299, 0.587, 0.114));
        // Use the luminosity as a grayscale value
        FragColor = vec4(colorLuminance, colorLuminance, colorLuminance, 1.0);
    } else {
        discard;
    }
}";

        private readonly string worldFragmentShaderSrc = @"
#version 330 core
in vec2 vUv;
in vec4 vColor;
out vec4 FragColor;
uniform sampler2D uAtlas;
uniform float uGlyphCutoff;   // Config.GlyphSphere.WorldGlyphCutoff, the world WEIGHT row
void main() {
    vec4 texSample = texture(uAtlas, vUv);
    float texLuminance = dot(texSample.rgb, vec3(0.299, 0.587, 0.114));

    if (texLuminance > uGlyphCutoff) {
        float colorLuminance = dot(vColor.rgb, vec3(0.299, 0.587, 0.114));

        if (vColor.a > 4.5) {
            // Region overlay - the rgb IS the colour, drawn as given.
            // Every branch below reduces the vertex colour to a luminance and re-tints it from
            // this alpha, which is what keeps the map to its three tones. The region view wants
            // one distinguishable colour per region and cannot be said in three tones, so it is
            // the one caller that opts out. Only the developer R key sets this.
            FragColor = vec4(vColor.rgb, 1.0);
        } else if (vColor.a > 3.5) {
            // Agricultural field - midpoint between grayscale and dark yellow
            float v = mix(0.2, 0.72, colorLuminance);
            FragColor = vec4(mix(colorLuminance, v, 0.5),
                             mix(colorLuminance, v * 0.84, 0.5),
                             colorLuminance * 0.5, 1.0);
        } else if (vColor.a > 2.5) {
            // Human construction - dark yellow / ochre scale
            float v = mix(0.2, 0.72, colorLuminance);
            FragColor = vec4(v, v * 0.84, v * 0.10, 1.0);
        } else if (vColor.a > 1.5) {
            // Water - dark purple scale
            float v = mix(0.28, 0.68, colorLuminance);
            FragColor = vec4(v * 0.45, 0.0, v, 1.0);
        } else {
            // Nature - grayscale
            FragColor = vec4(colorLuminance, colorLuminance, colorLuminance, 1.0);
        }
    } else {
        discard;
    }
}";

        private readonly string uiFragmentShaderSrc = @"
#version 330 core
in vec2 vUv;
in vec4 vColor;
out vec4 FragColor;
uniform sampler2D uAtlas;
uniform float uGlyphCutoff;   // Config.GlyphSphere.WorldGlyphCutoff, the world WEIGHT row
void main() {
    vec4 texSample = texture(uAtlas, vUv);
    float texLuminance = dot(texSample.rgb, vec3(0.299, 0.587, 0.114));
    
    if (texLuminance > uGlyphCutoff) {
        // Compute luminosity of the original vertex color
        float colorLuminance = dot(vColor.rgb, vec3(0.299, 0.587, 0.114));
        // Map luminosity to yellow scale: dark yellow (0.4, 0.4, 0.0) to bright yellow (1.0, 1.0, 0.0)
        float darkYellow = 0.4;
        float yellowValue = mix(darkYellow, 1.0, colorLuminance);
        // Boost brightness by using texLuminance as alpha to make thin glyphs appear brighter
        float brightness = min(1.0, yellowValue * (1.0 + texLuminance * 0.5));
        FragColor = vec4(brightness, brightness, 0.0, 1.0);
    } else {
        discard;
    }
}";

        private readonly string darkWorldFragmentShaderSrc = @"
#version 330 core
in vec2 vUv;
in vec4 vColor;
out vec4 FragColor;
uniform sampler2D uAtlas;
uniform float uGlyphCutoff;   // Config.GlyphSphere.WorldGlyphCutoff, the world WEIGHT row
uniform float uDarkeningFactor;
void main() {
    vec4 texSample = texture(uAtlas, vUv);
    float texLuminance = dot(texSample.rgb, vec3(0.299, 0.587, 0.114));

    if (texLuminance > uGlyphCutoff) {
        float colorLuminance = dot(vColor.rgb, vec3(0.299, 0.587, 0.114));

        if (vColor.a > 4.5) {
            // Region overlay, dimmed - see the note in the undimmed world shader
            FragColor = vec4(vColor.rgb * uDarkeningFactor, 1.0);
        } else if (vColor.a > 3.5) {
            // Agricultural field - midpoint between grayscale and dark yellow, dimmed
            float v = mix(0.2, 0.72, colorLuminance) * uDarkeningFactor;
            float L = colorLuminance * uDarkeningFactor;
            FragColor = vec4(mix(L, v, 0.5), mix(L, v * 0.84, 0.5), L * 0.5, 1.0);
        } else if (vColor.a > 2.5) {
            // Human construction - dark yellow, dimmed
            float v = mix(0.2, 0.72, colorLuminance) * uDarkeningFactor;
            FragColor = vec4(v, v * 0.84, v * 0.10, 1.0);
        } else if (vColor.a > 1.5) {
            // Water - dark purple, dimmed
            float v = mix(0.12, 0.6, colorLuminance) * uDarkeningFactor;
            FragColor = vec4(v * 0.45, 0.0, v, 1.0);
        } else {
            // Nature - grayscale, dimmed
            float darkenedLuminance = colorLuminance * uDarkeningFactor;
            FragColor = vec4(darkenedLuminance, darkenedLuminance, darkenedLuminance, 1.0);
        }
    } else {
        discard;
    }
}";

        private readonly string backgroundVertexShaderSrc = @"
#version 330 core
layout(location = 0) in vec3 aPosition;
uniform mat4 uView;
uniform mat4 uProj;
uniform mat4 uModel;
void main() { gl_Position = uProj * uView * uModel * vec4(aPosition, 1.0); }";

        private readonly string backgroundFragmentShaderSrc = @"
#version 330 core
out vec4 FragColor;
void main() { FragColor = vec4(0.0, 0.0, 0.0, 1.0); }";

        private readonly string debugVertexShaderSrc = @"
#version 330 core
layout(location = 0) in vec3 aPosition;
layout(location = 1) in vec3 aColor;
uniform mat4 uView;
uniform mat4 uProj;
out vec3 vColor;
void main() { gl_Position = uProj * uView * vec4(aPosition, 1.0); vColor = aColor; }";

        private readonly string debugFragmentShaderSrc = @"
#version 330 core
in vec3 vColor;
out vec4 FragColor;
void main() { FragColor = vec4(vColor, 1.0); }";

        // Pathfinding methods
        private void InitializePathfinding()
        {
            _pathfindingService = new PathfindingService();
            _graph = new GlyphSphereGraph(this);
            
            var debugInfo = _graph.GetDebugInfo();
            Console.WriteLine($"Pathfinding initialized: {debugInfo.nodes} nodes, {debugInfo.edges} edges, {debugInfo.avgConnections:F1} avg connections per node");
        }

        /// <summary>
        /// Gets the pathfinding graph for the sphere
        /// </summary>
        public GlyphSphereGraph? GetGraph() => _graph;

        /// <summary>
        /// Gets the pathfinding service
        /// </summary>
        public PathfindingService? GetPathfindingService() => _pathfindingService;

        /// <summary>
        /// Requests pathfinding between two vertices asynchronously
        /// </summary>
        public System.Threading.Tasks.Task<Cathedral.Pathfinding.Path?> FindPathAsync(int fromVertex, int toVertex)
        {
            if (_pathfindingService == null || _graph == null)
                throw new InvalidOperationException("Pathfinding not initialized");

            return _pathfindingService.FindPathAsync(_graph, fromVertex, toVertex);
        }

        /// <summary>
        /// Finds the closest vertex to a world position
        /// </summary>
        public int FindClosestVertex(Vector3 worldPosition)
        {
            if (_graph == null)
                return -1;

            var numericPos = new System.Numerics.Vector3(worldPosition.X, worldPosition.Y, worldPosition.Z);
            return _graph.FindClosestNode(numericPos);
        }

        /// <summary>
        /// Gets the triangle indices for the icosphere mesh
        /// </summary>
        public List<uint> GetTriangleIndices()
        {
            return new List<uint>(indices);
        }

        /// <summary>
        /// Centers the camera on a specific glyph, positioning it to focus on that location
        /// </summary>
        public void CenterCameraOnGlyph(int vertexIndex)
        {
            if (vertexIndex >= 0 && vertexIndex < vertices.Count)
            {
                Vector3 protagonistPosition = GetVertexPosition(vertexIndex);
                
                // Use the camera's focus method to center on the glyph position
                _camera.FocusOnPosition(protagonistPosition, true);
                
                // STEP 1: Position camera at protagonist position (this we know works)
                // Calculate the direction from sphere center to protagonist
                Vector3 fromCenterToProtagonist = protagonistPosition.Normalized();
                
                // STEP 2: Move camera back along the same line to create "drone above" effect
                // The camera should be on the line from center through protagonist, but at original distance
                // Camera positioning handled by Camera class
                
                // STEP 3: Calculate camera angles to look toward sphere center from drone position
                // camDir should point from drone position toward sphere center
                // Camera direction handled by Camera class
                
                // Camera parameters updated by Camera class
                
                // Store protagonist vertex for continuous debug ray rendering
                debugProtagonistVertex = vertexIndex;
                
                // Verify the calculation
                Vector3 calculatedCameraPos = _camera.GetCameraPosition();
                
                // One file-only line where there were seven on the console — two of which printed
                // the same value under different names, which is how long they had gone unread.
                Cathedral.GameLog.WriteToFileOnly(
                    $"Camera centred on protagonist at {protagonistPosition}; camera {calculatedCameraPos}, " +
                    $"distance {_camera.Distance:F2}, yaw {_camera.Yaw:F1}°, pitch {_camera.Pitch:F1}°");
            }
        }

        /// <summary>
        /// Adds a debug ray from camera position to protagonist glyph for visual debugging
        /// </summary>
        private void AddDebugCameraToProtagonistRay(int avatarVertexIndex)
        {
            if (avatarVertexIndex >= 0 && avatarVertexIndex < vertices.Count)
            {
                // Get camera position from the Camera class
                Vector3 cameraPos = _camera.GetCameraPosition();
                Vector3 avatarPos = GetVertexPosition(avatarVertexIndex);
                
                // Camera-to-protagonist debug ray: cyan camera marker, yellow protagonist marker
                debugVertices.Add(cameraPos);
                debugColors.Add(new Vector3(0.0f, 1.0f, 1.0f)); // Cyan for camera position
                
                debugVertices.Add(avatarPos);
                debugColors.Add(new Vector3(1.0f, 1.0f, 0.0f)); // Yellow for protagonist position (target)
            }
        }

        protected override void OnUnload()
        {
            _skyCloudRenderer?.Dispose();
            _pathfindingService?.Dispose();
            _terminal?.Dispose();
            Cathedral.Audio.AmbianceEngine.GameEventFired -= _postProcess.TriggerPulse;
            _postProcess.Dispose();
            base.OnUnload();
        }
    }
}