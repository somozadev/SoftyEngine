namespace SoftyEngine.Core;

/// <summary>
/// Data (and the small amount of behaviour that belongs to that data) attached to an <see cref="Entity"/>.
/// Systems find components through <see cref="Scene.GetComponents{T}"/>.
/// </summary>
public abstract class Component
{
    private Entity? _entity;

    public Entity Entity => _entity ?? throw new InvalidOperationException($"{GetType().Name} is not attached to an entity.");

    public bool IsAttached => _entity != null;

    /// <summary>True once the component (or its entity) has been removed from the scene.</summary>
    public bool IsDestroyed { get; private set; }

    internal void Attach(Entity entity) => _entity = entity;

    internal void Destroy()
    {
        IsDestroyed = true;
        OnDestroy();
    }

    /// <summary>Called after the component is added to an entity (the entity is already in its scene).</summary>
    protected internal virtual void OnAttach()
    {
    }

    /// <summary>Called when the component or its entity is removed.</summary>
    protected virtual void OnDestroy()
    {
    }
}
