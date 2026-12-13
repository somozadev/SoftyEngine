using SFML.System;
using SoftyEngine.Core;
using SoftyEngine.Maths;

namespace SoftyEngine.Physics.Bodies;

/// <summary>
/// Base of everything the <see cref="PhysicsWorld"/> simulates. The entity needs a <see cref="Core.Transform"/>:
/// the body spawns where the transform is, and the world writes the simulated position/rotation back to it.
/// </summary>
public abstract class PhysicsBody : Component
{
    protected Transform Transform { get; private set; } = null!;

    /// <summary>World-space AABB, refreshed by the collision broadphase every step.</summary>
    public BoundingBox Bounds { get; protected set; }

    /// <summary>Index assigned by the collision pipeline each step, used to visit every pair only once.</summary>
    internal int CollisionIndex { get; set; }

    public abstract bool ContainsPoint(Vector2f point);

    internal abstract void UpdateBounds(float margin);

    /// <summary>Copies the simulated pose into the entity's transform (physics runs in world space).</summary>
    internal abstract void SyncTransform();

    protected internal override void OnAttach()
    {
        Transform = Entity.GetRequired<Transform>();
    }
}
