using SFML.Graphics;
using SFML.System;
using SFML.Window;
using SoftyEngine.Core;
using SoftyEngine.Physics;
using SoftyEngine.Rendering;
using SoftyEngine.Sandbox.Ui;

namespace SoftyEngine.Sandbox;

/// <summary>The sandbox: a window with a physics scene you can fill with bodies and poke with the mouse.</summary>
internal sealed class SandboxApp : IDisposable
{
    private const float FixedDeltaTime = 1f / 60f;
    private const float MaxFrameTime = 0.25f; // avoids the "spiral of death" after a stall
    private const uint PreferredWidth = 1920, PreferredHeight = 1080;
    private static readonly Color PendingJointColor = new(255, 200, 60);

    private readonly RenderWindow _window;
    private readonly ImGuiSfmlBackend _imgui;
    private readonly Font _font;
    private readonly Text _hud;

    private readonly Scene _scene = new();
    private readonly PhysicsWorld _physics;
    private readonly RenderSystem _renderer;
    private readonly SandboxState _state = new();
    private readonly BodyFactory _factory;
    private readonly JointTool _jointTool;
    private readonly DebugPanel _panel;

    private bool _leftMouseHeld, _rightMouseHeld;
    private float _timeSinceSpawn, _accumulator;

    public SandboxApp()
    {
        _physics = _scene.AddSystem(new PhysicsWorld());
        _renderer = _scene.AddSystem(new RenderSystem());
        _factory = new BodyFactory(_scene, _state);
        _jointTool = new JointTool(_physics);
        _panel = new DebugPanel(_state, _physics, _jointTool, ResetScene);

        _window = CreateWindow();
        _imgui = new ImGuiSfmlBackend(_window);
        // Resolved next to the executable so it also works when launched from another directory.
        _font = new Font(Path.Combine(AppContext.BaseDirectory, "Fonts", "AldotheApache.ttf"));
        _hud = new Text("", _font, 24) { FillColor = Color.White, Position = new Vector2f(10, 10) };
        SubscribeToInput();
    }

    public void Run()
    {
        var clock = new Clock();
        while (_window.IsOpen)
        {
            _window.DispatchEvents();
            float deltaTime = clock.Restart().AsSeconds();
            _state.Fps = deltaTime > 0 ? 1f / deltaTime : 0f;
            deltaTime = MathF.Min(deltaTime, MaxFrameTime);

            _imgui.NewFrame(deltaTime);
            if (_state.ShowPanel) _panel.Draw();

            HandleMouse(deltaTime);
            StepPhysics(deltaTime);
            _scene.Update(deltaTime);
            Draw();
        }
    }

    private void HandleMouse(float deltaTime)
    {
        var mouse = MousePosition();
        // Scaled by deltaTime so the push doesn't depend on the frame rate.
        if (_leftMouseHeld && !_state.Paused)
            _physics.ApplyRadialPush(mouse, _state.PushStrengthPerSecond * deltaTime, _state.PushRadius);

        _timeSinceSpawn += deltaTime;
        if (_rightMouseHeld && _timeSinceSpawn >= _state.SpawnCooldown)
        {
            if (_state.SpawnRigid) _factory.SpawnRigidBody(mouse, _state.RigidShape);
            else _factory.SpawnSoftBody(mouse, _state.SoftShape);
            _timeSinceSpawn = 0f;
        }
    }

    /// <summary>Fixed time step. While paused, N advances exactly one step.</summary>
    private void StepPhysics(float deltaTime)
    {
        if (_state.Paused)
        {
            _accumulator = 0;
            if (_state.StepRequested) _scene.FixedUpdate(FixedDeltaTime);
        }
        else
        {
            _accumulator += deltaTime;
            while (_accumulator >= FixedDeltaTime)
            {
                _scene.FixedUpdate(FixedDeltaTime);
                _accumulator -= FixedDeltaTime;
            }
        }

        _state.StepRequested = false;
    }

    private void Draw()
    {
        _window.Clear(BodyFactory.Background);
        _scene.Render(_window);

        var mouse = MousePosition();
        if (_jointTool.Pending is { } anchor)
            _renderer.DrawLine(_window, anchor.WorldPosition, mouse, PendingJointColor, new Color(PendingJointColor) { A = 90 });

        string mode = _state.SpawnRigid ? "rigidbody" : "softbody";
        _hud.DisplayedString =
            $"FPS: {_state.Fps:F1}\n    Entities: {_scene.Entities.Count}\n    Mousepos: {mouse.X} , {mouse.Y}" +
            $"\n    Mode: {mode}\n    Type: {_state.SelectedShape}" + (_state.Paused ? "\n    PAUSED" : "");
        _window.Draw(_hud);

        _imgui.Render();
        _window.Display();
    }

    private void SubscribeToInput()
    {
        _window.MouseButtonPressed += (_, e) =>
        {
            if (_imgui.WantCaptureMouse) return; // clicking the panel must not spawn/push bodies
            if (e.Button == Mouse.Button.Left) _leftMouseHeld = true;
            if (e.Button == Mouse.Button.Right) _rightMouseHeld = true;
        };
        _window.MouseButtonReleased += (_, e) =>
        {
            if (e.Button == Mouse.Button.Left) _leftMouseHeld = false;
            if (e.Button == Mouse.Button.Right) _rightMouseHeld = false;
        };
        _window.KeyPressed += (_, e) =>
        {
            if (_imgui.WantCaptureKeyboard) return; // typing in a panel field
            OnKeyPressed(e.Code);
        };
    }

    private void OnKeyPressed(Keyboard.Key key)
    {
        switch (key)
        {
            case Keyboard.Key.Space: _state.SpawnRigid = !_state.SpawnRigid; break;
            case Keyboard.Key.R: ResetScene(); break;
            case Keyboard.Key.P: _state.Paused = !_state.Paused; break;
            case Keyboard.Key.N: _state.StepRequested = true; break;
            case Keyboard.Key.H: _state.ShowPanel = !_state.ShowPanel; break;
            case Keyboard.Key.J: _jointTool.Pick(MousePosition()); break;
            case Keyboard.Key.Escape: _jointTool.Cancel(); break;
            // Ctrl, or Cmd on macOS, cycles the shape.
            case Keyboard.Key.LControl or Keyboard.Key.RControl or Keyboard.Key.LSystem or Keyboard.Key.RSystem:
                _state.CycleShape();
                break;
        }
    }

    private void ResetScene()
    {
        _scene.Clear();
        _jointTool.Cancel();
    }

    private Vector2f MousePosition()
    {
        var position = Mouse.GetPosition(_window);
        return new Vector2f(position.X, position.Y);
    }

    private RenderWindow CreateWindow()
    {
        // Fit the window to the screen (e.g. a laptop display is smaller than 1920x1080).
        var desktop = VideoMode.DesktopMode;
        uint width = Math.Min(PreferredWidth, (uint)(desktop.Width * 0.9f));
        uint height = Math.Min(PreferredHeight, (uint)(desktop.Height * 0.85f));

        var window = new RenderWindow(new VideoMode(width, height), "SoftyEngine", Styles.Default);
        window.Closed += (_, _) => window.Close();
        window.Resized += (_, e) => ApplyWindowSize(window, e.Width, e.Height);
        ApplyWindowSize(window, window.Size.X, window.Size.Y);
        // VSync caps the frame rate to the display refresh instead of spinning a CPU core at 100%.
        window.SetVerticalSyncEnabled(true);
        return window;
    }

    /// <summary>The window is the world: bodies are kept inside it, and the view maps 1 unit to 1 pixel.</summary>
    private void ApplyWindowSize(RenderWindow window, uint width, uint height)
    {
        _physics.Settings.WorldSize = new Vector2f(width, height);
        window.SetView(new View(new FloatRect(0, 0, width, height)));
    }

    public void Dispose()
    {
        _imgui.Dispose();
        _hud.Dispose();
        _font.Dispose();
        _window.Dispose();
    }
}
