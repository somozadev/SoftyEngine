using SFML.Graphics;

namespace SoftyEngine.Core;

/// <summary>
/// Logic that runs over the components of a <see cref="Scene"/>. Override only the passes the system needs:
/// <see cref="FixedUpdate"/> (simulation, fixed time step), <see cref="Update"/> (once per frame) and
/// <see cref="Render"/>.
/// </summary>
public abstract class SceneSystem
{
    private Scene? _scene;

    public Scene Scene => _scene ?? throw new InvalidOperationException($"{GetType().Name} has not been added to a scene.");

    internal void AddTo(Scene scene) => _scene = scene;

    public virtual void FixedUpdate(float fixedDeltaTime)
    {
    }

    public virtual void Update(float deltaTime)
    {
    }

    public virtual void Render(RenderTarget target)
    {
    }
}
