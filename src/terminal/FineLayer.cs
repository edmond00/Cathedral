using System;
using System.Collections.Generic;
using Cathedral;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using Cathedral.Terminal.Utils;

namespace Cathedral.Terminal
{
    /// <summary>
    /// A second grid over the main terminal, its cells half the size: two by two of them in every
    /// main cell, so a picture drawn here has twice the definition in the same room.
    ///
    /// <para><b>The main terminal stays the authority over what is shown where.</b> This layer is
    /// drawn only through the main cells marked <see cref="TerminalCell.Fine"/> (by
    /// <see cref="TerminalHUD.MarkFine"/>), and any write to such a cell takes the mark away. So a
    /// box, a menu or a pause screen drawn over a picture hides it, with nobody having to tell this
    /// layer it is no longer wanted, exactly as it would hide a picture drawn in the main cells.</para>
    ///
    /// <para>A cell marked <see cref="TerminalCell.FineOver"/> instead keeps its own glyph, drawn by the
    /// main pass, and its half cells are drawn over it: one whose ground has an alpha under 1 lets
    /// the glyph show through, tinted. The same rule of authority holds for both marks.</para>
    ///
    /// <para>Coordinates are in half cells: (2x, 2y) is the top-left quarter of main cell (x, y).
    /// It shares the main terminal's atlas and shaders; one extra instanced draw a frame, of the
    /// half cells under marked main cells only.</para>
    /// </summary>
    public sealed class FineLayer : IDisposable
    {
        private readonly TerminalView _main;
        private readonly TerminalView _view;
        private readonly GlyphAtlas _atlas;

        private int _program, _vao, _vbo, _ebo, _instanceVbo;
        private TerminalInstance[] _instances;
        private int _count;
        private int _atlasVersion = -1;
        private Vector2i _lastWindow;
        private readonly List<int> _holes = new();
        private readonly List<int> _lastHoles = new();
        private bool _disposed;

        private static readonly float[] Quad = { -0.5f, -0.5f, 0f, 0f, 0.5f, -0.5f, 1f, 0f, 0.5f, 0.5f, 1f, 1f, -0.5f, 0.5f, 0f, 1f };
        private static readonly uint[] Indices = { 0, 1, 2, 2, 3, 0 };

        public FineLayer(TerminalView main, GlyphAtlas atlas)
        {
            _main = main;
            _atlas = atlas;
            _view = new TerminalView(main.Width * 2, main.Height * 2);
            _view.Fill(' ', Colors.White, Colors.Black);
            _instances = new TerminalInstance[_view.Width * _view.Height];
            InitializeGL();
        }

        public int Width => _view.Width;
        public int Height => _view.Height;

        /// <summary>Sets one half cell. Out of the grid is ignored.</summary>
        public void SetCell(int fx, int fy, char c, Vector4 fg, Vector4 bg)
        {
            if (fx < 0 || fy < 0 || fx >= _view.Width || fy >= _view.Height) return;
            var cell = _view[fx, fy];
            cell.Set(c, fg, bg);
            // Only a real change rebuilds the instances. The view's own HasChanges is not raised by a
            // write to a cell, and a picture revealed over 2.5 s with its covered cells all marked from
            // the start changes nothing else: the layer kept the rows of its first rebuild until a
            // resize. (TerminalView.SetCell would raise it on every write, a rebuild every frame.)
            if (cell.IsDirty) _changed = true;
        }

        private bool _changed = true;

        public TerminalCell this[int fx, int fy] => _view[fx, fy];

        private void InitializeGL()
        {
            int vs = Compile(ShaderType.VertexShader, ShaderSource.Load("terminal.vert"));
            int fs = Compile(ShaderType.FragmentShader, ShaderSource.Load("terminal.frag"));
            _program = GL.CreateProgram();
            GL.AttachShader(_program, vs);
            GL.AttachShader(_program, fs);
            GL.LinkProgram(_program);
            GL.GetProgram(_program, GetProgramParameterName.LinkStatus, out int ok);
            if (ok == 0) throw new Exception($"Fine layer shader link failed: {GL.GetProgramInfoLog(_program)}");
            GL.DeleteShader(vs);
            GL.DeleteShader(fs);

            _vao = GL.GenVertexArray();
            GL.BindVertexArray(_vao);
            _vbo = GL.GenBuffer();
            GL.BindBuffer(BufferTarget.ArrayBuffer, _vbo);
            GL.BufferData(BufferTarget.ArrayBuffer, Quad.Length * sizeof(float), Quad, BufferUsageHint.StaticDraw);
            _ebo = GL.GenBuffer();
            GL.BindBuffer(BufferTarget.ElementArrayBuffer, _ebo);
            GL.BufferData(BufferTarget.ElementArrayBuffer, Indices.Length * sizeof(uint), Indices, BufferUsageHint.StaticDraw);
            GL.EnableVertexAttribArray(0);
            GL.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, 4 * sizeof(float), 0);
            GL.EnableVertexAttribArray(1);
            GL.VertexAttribPointer(1, 2, VertexAttribPointerType.Float, false, 4 * sizeof(float), 2 * sizeof(float));

            _instanceVbo = GL.GenBuffer();
            GL.BindBuffer(BufferTarget.ArrayBuffer, _instanceVbo);
            GL.BufferData(BufferTarget.ArrayBuffer, _instances.Length * TerminalInstance.SizeInBytes, IntPtr.Zero, BufferUsageHint.DynamicDraw);
            int stride = TerminalInstance.SizeInBytes;
            // The same layout as TerminalRenderer and PopupRenderer: the three share terminal.vert.
            Attrib(2, 3, 0);
            Attrib(3, 2, 3);
            Attrib(4, 4, 5);
            Attrib(5, 4, 9);
            Attrib(6, 4, 13);
            Attrib(7, 1, 17);
            GL.BindVertexArray(0);

            void Attrib(int loc, int size, int offsetFloats)
            {
                GL.EnableVertexAttribArray(loc);
                GL.VertexAttribPointer(loc, size, VertexAttribPointerType.Float, false, stride, offsetFloats * sizeof(float));
                GL.VertexAttribDivisor(loc, 1);
            }
        }

        private static int Compile(ShaderType type, string source)
        {
            int s = GL.CreateShader(type);
            GL.ShaderSource(s, source);
            GL.CompileShader(s);
            GL.GetShader(s, ShaderParameter.CompileStatus, out int ok);
            if (ok == 0) throw new Exception($"Fine layer {type} compile failed: {GL.GetShaderInfoLog(s)}");
            return s;
        }

        /// <summary>
        /// Draws the half cells under every marked main cell, laid out as the main terminal lays
        /// itself out. Nothing at all when no main cell is marked.
        /// </summary>
        public void Render(Vector2i windowSize)
        {
            if (_disposed) return;

            _holes.Clear();
            for (int y = 0; y < _main.Height; y++)
            for (int x = 0; x < _main.Width; x++)
                if (_main[x, y].Fine || _main[x, y].FineOver) _holes.Add(y * _main.Width + x);
            if (_holes.Count == 0) { _lastHoles.Clear(); return; }

            bool sameHoles = _holes.Count == _lastHoles.Count;
            for (int i = 0; sameHoles && i < _holes.Count; i++) sameHoles = _holes[i] == _lastHoles[i];
            if (!sameHoles || _changed || _atlasVersion != _atlas.Version || windowSize != _lastWindow)
                Rebuild(windowSize);
            if (_count == 0) return;

            Matrix4 projection = Matrix4.CreateOrthographicOffCenter(0, windowSize.X, windowSize.Y, 0, -1f, 1f);
            GL.Disable(EnableCap.DepthTest);
            GL.Enable(EnableCap.Blend);
            GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
            GL.UseProgram(_program);
            GL.UniformMatrix4(GL.GetUniformLocation(_program, "uProjection"), false, ref projection);
            GL.Uniform1(GL.GetUniformLocation(_program, "uDarkenFactor"), 1.0f);
            GL.Uniform1(GL.GetUniformLocation(_program, "uGlyphScale"), Config.Terminal.GlyphScale);
            GL.Uniform1(GL.GetUniformLocation(_program, "uGlyphGamma"), Config.Terminal.GlyphAlphaGamma);
            GL.ActiveTexture(TextureUnit.Texture0);
            GL.BindTexture(TextureTarget.Texture2D, _atlas.TextureId);
            GL.Uniform1(GL.GetUniformLocation(_program, "uGlyphAtlas"), 0);
            GL.BindVertexArray(_vao);
            int pass = GL.GetUniformLocation(_program, "uRenderPass");
            GL.Uniform1(pass, 0);
            GL.DrawElementsInstanced(PrimitiveType.Triangles, Indices.Length, DrawElementsType.UnsignedInt, IntPtr.Zero, _count);
            GL.Uniform1(pass, 1);
            GL.DrawElementsInstanced(PrimitiveType.Triangles, Indices.Length, DrawElementsType.UnsignedInt, IntPtr.Zero, _count);
            GL.BindVertexArray(0);
            GL.UseProgram(0);
            GL.BindTexture(TextureTarget.Texture2D, 0);
            GL.Disable(EnableCap.Blend);
            GL.Enable(EnableCap.DepthTest);
        }

        private void Rebuild(Vector2i windowSize)
        {
            // One atlas rebuild up front, before any UV is read (see TerminalRenderer).
            _atlas.EnsureGlyphs(GlyphsUnderHoles());

            // The main terminal's own layout: fitted to the window by its aspect, centred.
            float aspect = (float)_main.Width / _main.Height;
            Vector2 size, offset;
            if ((float)windowSize.X / windowSize.Y > aspect)
            {
                size = new Vector2(windowSize.Y * aspect, windowSize.Y);
                offset = new Vector2((windowSize.X - size.X) * 0.5f, 0);
            }
            else
            {
                size = new Vector2(windowSize.X, windowSize.X / aspect);
                offset = new Vector2(0, (windowSize.Y - size.Y) * 0.5f);
            }
            var cell = new Vector2(size.X / _view.Width, size.Y / _view.Height);

            _count = 0;
            foreach (int h in _holes)
            {
                int mx = h % _main.Width, my = h / _main.Width;
                for (int dy = 0; dy < 2; dy++)
                for (int dx = 0; dx < 2; dx++)
                {
                    int fx = mx * 2 + dx, fy = my * 2 + dy;
                    var c = _view[fx, fy];
                    _instances[_count++] = new TerminalInstance(
                        new Vector3(offset.X + (fx + 0.5f) * cell.X, offset.Y + (fy + 0.5f) * cell.Y, 0f),
                        cell, _atlas.GetGlyph(c.Character).UvRect, c.TextColor, c.BackgroundColor,
                        Config.GlyphSizeFactors.GetQuadScale(c.Character));
                }
            }

            GL.BindBuffer(BufferTarget.ArrayBuffer, _instanceVbo);
            GL.BufferSubData(BufferTarget.ArrayBuffer, IntPtr.Zero, _count * TerminalInstance.SizeInBytes, _instances);
            GL.BindBuffer(BufferTarget.ArrayBuffer, 0);

            _lastHoles.Clear();
            _lastHoles.AddRange(_holes);
            _atlasVersion = _atlas.Version;
            _lastWindow = windowSize;
            _view.MarkAllClean();
            _changed = false;
        }

        private IEnumerable<char> GlyphsUnderHoles()
        {
            foreach (int h in _holes)
            {
                int mx = h % _main.Width, my = h / _main.Width;
                for (int dy = 0; dy < 2; dy++)
                for (int dx = 0; dx < 2; dx++)
                    yield return _view[mx * 2 + dx, my * 2 + dy].Character;
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            if (_program != 0) GL.DeleteProgram(_program);
            if (_vao != 0) GL.DeleteVertexArray(_vao);
            if (_vbo != 0) GL.DeleteBuffer(_vbo);
            if (_ebo != 0) GL.DeleteBuffer(_ebo);
            if (_instanceVbo != 0) GL.DeleteBuffer(_instanceVbo);
            _disposed = true;
        }
    }
}
