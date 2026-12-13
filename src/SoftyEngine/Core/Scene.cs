using System.Collections;
using SFML.Graphics;

namespace SoftyEngine.Core;

/// <summary>
/// Owns entities, the systems that run on them and an index of their components by type, so systems can ask
/// for "every RigidBody" (or every PhysicsBody, which includes subclasses) without global state.
/// </summary>
public sealed class Scene
{
    private readonly List<Entity> _entities = new();
    private readonly List<SceneSystem> _systems = new();
    private readonly Dictionary<Type, IList> _componentsByType = new();

    public IReadOnlyList<Entity> Entities => _entities;

    public Entity CreateEntity(string name = "Entity")
    {
        var entity = new Entity(this, name);
        _entities.Add(entity);
        return entity;
    }

    /// <summary>Destroys the entity and, like most engines, every entity parented to it.</summary>
    public void Destroy(Entity entity)
    {
        if (!_entities.Remove(entity)) return;

        if (entity.Get<Transform>() is { } transform)
        {
            foreach (var child in transform.Children.ToList())
                Destroy(child.Entity);
        }

        entity.DestroyComponents();
    }

    public void Clear()
    {
        foreach (var entity in _entities.ToList())
            Destroy(entity);
    }

    /// <summary>Every component of type <typeparamref name="T"/> (including subclasses), in creation order.</summary>
    public IReadOnlyList<T> GetComponents<T>() where T : Component =>
        _componentsByType.TryGetValue(typeof(T), out var list) ? (List<T>)list : Array.Empty<T>();

    public T AddSystem<T>(T system) where T : SceneSystem
    {
        system.AddTo(this);
        _systems.Add(system);
        return system;
    }

    public T GetSystem<T>() where T : SceneSystem =>
        _systems.OfType<T>().FirstOrDefault() ??
        throw new InvalidOperationException($"The scene has no {typeof(T).Name}.");

    public void FixedUpdate(float fixedDeltaTime)
    {
        foreach (var system in _systems) system.FixedUpdate(fixedDeltaTime);
    }

    public void Update(float deltaTime)
    {
        foreach (var system in _systems) system.Update(deltaTime);
    }

    public void Render(RenderTarget target)
    {
        foreach (var system in _systems) system.Render(target);
    }

    internal void Register(Component component)
    {
        for (var type = component.GetType(); type != typeof(Component); type = type.BaseType!)
            ListFor(type).Add(component);
    }

    internal void Unregister(Component component)
    {
        for (var type = component.GetType(); type != typeof(Component); type = type.BaseType!)
            ListFor(type).Remove(component);
    }

    private IList ListFor(Type type)
    {
        if (!_componentsByType.TryGetValue(type, out var list))
        {
            list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(type))!;
            _componentsByType[type] = list;
        }

        return list;
    }
}
