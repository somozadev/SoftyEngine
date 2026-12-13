using System.Runtime.InteropServices;
using ImGuiNET;
using SFML.Graphics;
using SFML.System;
using SFML.Window;
using NVector2 = System.Numerics.Vector2;

namespace SoftyEngine.Sandbox.Ui;

/// <summary>
/// Dear ImGui backend for SFML: feeds window input to ImGui and draws its output with SFML.
/// Usage per frame: <see cref="NewFrame"/>, build UI with ImGui.*, then <see cref="Render"/> before Display().
/// </summary>
internal sealed class ImGuiSfmlBackend : IDisposable
{
    private readonly RenderWindow _window;
    private readonly IntPtr _context;
    private readonly Texture _fontTexture;
    private readonly IntPtr _fontTextureId = new(1);
    private readonly View _clipView = new();
    private Vertex[] _vertices = new Vertex[4096];

    /// <summary>True while the mouse is over an ImGui window: the game should ignore mouse input then.</summary>
    public bool WantCaptureMouse => ImGui.GetIO().WantCaptureMouse;

    /// <summary>True while an ImGui text field has focus: the game should ignore key presses then.</summary>
    public bool WantCaptureKeyboard => ImGui.GetIO().WantCaptureKeyboard;

    public unsafe ImGuiSfmlBackend(RenderWindow window)
    {
        _window = window;
        _context = ImGui.CreateContext();
        ImGui.SetCurrentContext(_context);
        ImGui.StyleColorsDark();

        var io = ImGui.GetIO();
        io.NativePtr->IniFilename = null; // don't write imgui.ini into the working directory
        io.BackendFlags |= ImGuiBackendFlags.RendererHasVtxOffset;
        io.Fonts.AddFontDefault();

        // Upload the font atlas as an SFML texture.
        io.Fonts.GetTexDataAsRGBA32(out IntPtr pixels, out int width, out int height, out int bytesPerPixel);
        var data = new byte[width * height * bytesPerPixel];
        Marshal.Copy(pixels, data, 0, data.Length);
        _fontTexture = new Texture(new Image((uint)width, (uint)height, data));
        io.Fonts.SetTexID(_fontTextureId);
        io.Fonts.ClearTexData();

        window.MouseMoved += (_, e) => ImGui.GetIO().AddMousePosEvent(e.X, e.Y);
        window.MouseButtonPressed += (_, e) => OnMouseButton(e.Button, true);
        window.MouseButtonReleased += (_, e) => OnMouseButton(e.Button, false);
        window.MouseWheelScrolled += (_, e) =>
        {
            if (e.Wheel == Mouse.Wheel.VerticalWheel) ImGui.GetIO().AddMouseWheelEvent(0, e.Delta);
            else ImGui.GetIO().AddMouseWheelEvent(e.Delta, 0);
        };
        window.KeyPressed += (_, e) => OnKey(e, true);
        window.KeyReleased += (_, e) => OnKey(e, false);
        window.TextEntered += (_, e) =>
        {
            // SFML sends control characters too (backspace, enter...), which are handled as keys instead.
            foreach (var c in e.Unicode)
                if (c >= 32 && c != 127) ImGui.GetIO().AddInputCharacter(c);
        };
        window.GainedFocus += (_, _) => ImGui.GetIO().AddFocusEvent(true);
        window.LostFocus += (_, _) => ImGui.GetIO().AddFocusEvent(false);
    }

    public void NewFrame(float deltaTime)
    {
        ImGui.SetCurrentContext(_context);
        var io = ImGui.GetIO();
        io.DisplaySize = new NVector2(_window.Size.X, _window.Size.Y);
        io.DisplayFramebufferScale = NVector2.One;
        io.DeltaTime = deltaTime > 0 ? deltaTime : 1f / 60f;
        ImGui.NewFrame();
    }

    public void Render()
    {
        ImGui.Render();
        Draw(ImGui.GetDrawData());
    }

    private void Draw(ImDrawDataPtr drawData)
    {
        if (drawData.CmdListsCount == 0) return;

        // Copy: GetView() returns a view tied to the window's current one, which SetView(_clipView) changes.
        using var previousView = new View(_window.GetView());
        float windowWidth = _window.Size.X, windowHeight = _window.Size.Y;
        var displayPos = drawData.DisplayPos;
        var textureSize = new Vector2f(_fontTexture.Size.X, _fontTexture.Size.Y);
        var states = new RenderStates(BlendMode.Alpha, SFML.Graphics.Transform.Identity, _fontTexture, null);

        for (int n = 0; n < drawData.CmdListsCount; n++)
        {
            var cmdList = drawData.CmdLists[n];
            var vtx = cmdList.VtxBuffer;
            var idx = cmdList.IdxBuffer;

            for (int c = 0; c < cmdList.CmdBuffer.Size; c++)
            {
                var cmd = cmdList.CmdBuffer[c];
                if (cmd.UserCallback != IntPtr.Zero || cmd.ElemCount == 0) continue;
                if (cmd.TextureId != _fontTextureId) continue; // only the font atlas is supported

                // Clip rectangle in window pixels.
                float x1 = MathF.Max(cmd.ClipRect.X - displayPos.X, 0);
                float y1 = MathF.Max(cmd.ClipRect.Y - displayPos.Y, 0);
                float x2 = MathF.Min(cmd.ClipRect.Z - displayPos.X, windowWidth);
                float y2 = MathF.Min(cmd.ClipRect.W - displayPos.Y, windowHeight);
                if (x2 <= x1 || y2 <= y1) continue;

                // SFML 2.6 has no scissor test: a view whose viewport is exactly the clip rectangle has the same
                // effect (everything outside it is not drawn).
                _clipView.Reset(new FloatRect(x1, y1, x2 - x1, y2 - y1));
                _clipView.Viewport = new FloatRect(x1 / windowWidth, y1 / windowHeight,
                    (x2 - x1) / windowWidth, (y2 - y1) / windowHeight);
                _window.SetView(_clipView);

                // SFML has no index buffers, so expand the indexed triangles.
                int count = (int)cmd.ElemCount;
                if (_vertices.Length < count)
                    _vertices = new Vertex[Math.Max(count, _vertices.Length * 2)];
                for (int i = 0; i < count; i++)
                {
                    var v = vtx[idx[(int)cmd.IdxOffset + i] + (int)cmd.VtxOffset];
                    uint col = v.col; // packed as 0xAABBGGRR
                    _vertices[i] = new Vertex(
                        new Vector2f(v.pos.X - displayPos.X, v.pos.Y - displayPos.Y),
                        new Color((byte)col, (byte)(col >> 8), (byte)(col >> 16), (byte)(col >> 24)),
                        new Vector2f(v.uv.X * textureSize.X, v.uv.Y * textureSize.Y)); // SFML 2 uses pixel UVs
                }

                _window.Draw(_vertices, 0, (uint)count, PrimitiveType.Triangles, states);
            }
        }

        _window.SetView(previousView);
    }

    private static void OnMouseButton(Mouse.Button button, bool down)
    {
        int index = button switch
        {
            Mouse.Button.Left => 0,
            Mouse.Button.Right => 1,
            Mouse.Button.Middle => 2,
            _ => -1
        };
        if (index >= 0) ImGui.GetIO().AddMouseButtonEvent(index, down);
    }

    private static void OnKey(KeyEventArgs e, bool down)
    {
        var io = ImGui.GetIO();
        io.AddKeyEvent(ImGuiKey.ModCtrl, e.Control);
        io.AddKeyEvent(ImGuiKey.ModShift, e.Shift);
        io.AddKeyEvent(ImGuiKey.ModAlt, e.Alt);
        io.AddKeyEvent(ImGuiKey.ModSuper, e.System); // Cmd on macOS

        var key = MapKey(e.Code);
        if (key != ImGuiKey.None) io.AddKeyEvent(key, down);
    }

    private static ImGuiKey MapKey(Keyboard.Key key)
    {
        if (key >= Keyboard.Key.A && key <= Keyboard.Key.Z)
            return ImGuiKey.A + (key - Keyboard.Key.A);
        if (key >= Keyboard.Key.Num0 && key <= Keyboard.Key.Num9)
            return ImGuiKey._0 + (key - Keyboard.Key.Num0);

        return key switch
        {
            Keyboard.Key.Tab => ImGuiKey.Tab,
            Keyboard.Key.Left => ImGuiKey.LeftArrow,
            Keyboard.Key.Right => ImGuiKey.RightArrow,
            Keyboard.Key.Up => ImGuiKey.UpArrow,
            Keyboard.Key.Down => ImGuiKey.DownArrow,
            Keyboard.Key.PageUp => ImGuiKey.PageUp,
            Keyboard.Key.PageDown => ImGuiKey.PageDown,
            Keyboard.Key.Home => ImGuiKey.Home,
            Keyboard.Key.End => ImGuiKey.End,
            Keyboard.Key.Insert => ImGuiKey.Insert,
            Keyboard.Key.Delete => ImGuiKey.Delete,
            Keyboard.Key.Backspace => ImGuiKey.Backspace,
            Keyboard.Key.Space => ImGuiKey.Space,
            Keyboard.Key.Enter => ImGuiKey.Enter,
            Keyboard.Key.Escape => ImGuiKey.Escape,
            Keyboard.Key.Period => ImGuiKey.Period,
            Keyboard.Key.Comma => ImGuiKey.Comma,
            Keyboard.Key.Hyphen => ImGuiKey.Minus,
            Keyboard.Key.LControl => ImGuiKey.LeftCtrl,
            Keyboard.Key.RControl => ImGuiKey.RightCtrl,
            Keyboard.Key.LShift => ImGuiKey.LeftShift,
            Keyboard.Key.RShift => ImGuiKey.RightShift,
            Keyboard.Key.LAlt => ImGuiKey.LeftAlt,
            Keyboard.Key.RAlt => ImGuiKey.RightAlt,
            Keyboard.Key.LSystem => ImGuiKey.LeftSuper,
            Keyboard.Key.RSystem => ImGuiKey.RightSuper,
            _ => ImGuiKey.None
        };
    }

    public void Dispose()
    {
        ImGui.DestroyContext(_context);
        _fontTexture.Dispose();
        _clipView.Dispose();
    }
}
