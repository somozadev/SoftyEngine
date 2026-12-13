using SFML.System;
using SoftyEngine.Maths;

namespace SoftyEngine.Core;

/// <summary>
/// Position / rotation / scale of an entity, optionally relative to a parent Transform.
/// <see cref="Position"/>, <see cref="Rotation"/> and <see cref="Scale"/> are local (relative to the parent);
/// the Global* properties are in world space. Without a parent both are the same. Rotation is in radians.
/// </summary>
public sealed class Transform : Component
{
    private readonly List<Transform> _children = new();

    public Transform()
    {
    }

    public Transform(Vector2f position, float rotation = 0)
    {
        Position = position;
        Rotation = rotation;
    }

    public Vector2f Position { get; set; }
    public float Rotation { get; set; }
    public Vector2f Scale { get; set; } = new(1, 1);

    public Transform? Parent { get; private set; }
    public IReadOnlyList<Transform> Children => _children;

    public Vector2f GlobalPosition
    {
        get => Parent?.TransformPoint(Position) ?? Position;
        set => Position = Parent?.InverseTransformPoint(value) ?? value;
    }

    public float GlobalRotation
    {
        get => Parent == null ? Rotation : Parent.GlobalRotation + Rotation;
        set => Rotation = Parent == null ? value : value - Parent.GlobalRotation;
    }

    public Vector2f GlobalScale => Parent == null
        ? Scale
        : new Vector2f(Parent.GlobalScale.X * Scale.X, Parent.GlobalScale.Y * Scale.Y);

    /// <summary>
    /// Attaches this transform to <paramref name="parent"/> (or detaches it with null).
    /// With <paramref name="keepWorldPosition"/> the object stays where it is on screen; otherwise its current
    /// local values are reinterpreted relative to the new parent.
    /// </summary>
    public void SetParent(Transform? parent, bool keepWorldPosition = true)
    {
        if (parent == Parent) return;
        for (var ancestor = parent; ancestor != null; ancestor = ancestor.Parent)
        {
            if (ancestor == this)
                throw new InvalidOperationException("A transform cannot be parented to itself or a descendant.");
        }

        var worldPosition = GlobalPosition;
        var worldRotation = GlobalRotation;

        Parent?._children.Remove(this);
        Parent = parent;
        parent?._children.Add(this);

        if (keepWorldPosition)
        {
            GlobalPosition = worldPosition;
            GlobalRotation = worldRotation;
        }
    }

    /// <summary>Local point (relative to this transform) → world space.</summary>
    public Vector2f TransformPoint(Vector2f localPoint)
    {
        var scale = GlobalScale;
        var scaled = new Vector2f(localPoint.X * scale.X, localPoint.Y * scale.Y);
        return GlobalPosition + Vector2Utils.Rotate(scaled, GlobalRotation);
    }

    /// <summary>World point → local space of this transform.</summary>
    public Vector2f InverseTransformPoint(Vector2f worldPoint)
    {
        var scale = GlobalScale;
        var unrotated = Vector2Utils.Rotate(worldPoint - GlobalPosition, -GlobalRotation);
        return new Vector2f(unrotated.X / scale.X, unrotated.Y / scale.Y);
    }

    /// <summary>Local direction → world space (rotation only).</summary>
    public Vector2f TransformDirection(Vector2f localDirection) => Vector2Utils.Rotate(localDirection, GlobalRotation);

    public void Translate(Vector2f translation) => Position += translation;

    public void Rotate(float angle) => Rotation += angle;

    protected override void OnDestroy()
    {
        // Children are destroyed by Scene.Destroy; here we only unlink this transform from the tree.
        SetParent(null);
        foreach (var child in _children.ToList())
            child.SetParent(null);
    }
}
