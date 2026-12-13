namespace SoftyEngine.Core;

/// <summary>A named bag of components that lives in a <see cref="Scene"/>. Create it with <see cref="Scene.CreateEntity"/>.</summary>
public sealed class Entity
{
    private readonly List<Component> _components = new();

    internal Entity(Scene scene, string name)
    {
        Scene = scene;
        Name = name;
    }

    public Scene Scene { get; }
    public string Name { get; }
    public bool IsDestroyed { get; private set; }
    public IReadOnlyList<Component> Components => _components;

    /// <summary>Attaches <paramref name="component"/> and registers it in the scene. Returns it for chaining.</summary>
    public T Add<T>(T component) where T : Component
    {
        if (IsDestroyed) throw new InvalidOperationException($"Entity '{Name}' has been destroyed.");
        if (component.IsAttached) throw new InvalidOperationException($"{typeof(T).Name} is already attached to an entity.");

        component.Attach(this);
        _components.Add(component);
        Scene.Register(component);
        component.OnAttach();
        return component;
    }

    /// <summary>Detaches and destroys a single component.</summary>
    public void Remove(Component component)
    {
        if (!_components.Remove(component)) return;
        Scene.Unregister(component);
        component.Destroy();
    }

    public T? Get<T>() where T : Component => _components.OfType<T>().FirstOrDefault();

    public T GetRequired<T>() where T : Component =>
        Get<T>() ?? throw new InvalidOperationException($"Entity '{Name}' needs a {typeof(T).Name} component.");

    public IEnumerable<T> GetAll<T>() where T : Component => _components.OfType<T>();

    internal void DestroyComponents()
    {
        IsDestroyed = true;
        // Last added first, so components can still rely on the ones they were built on.
        for (int i = _components.Count - 1; i >= 0; i--)
            Remove(_components[i]);
    }
}
