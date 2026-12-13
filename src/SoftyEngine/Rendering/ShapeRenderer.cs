using SFML.Graphics;
using SoftyEngine.Core;

namespace SoftyEngine.Rendering;

/// <summary>Draws an SFML shape at the entity's <see cref="Transform"/> (world position, rotation and scale).</summary>
public sealed class ShapeRenderer(Shape shape) : Component
{
    public Shape Shape { get; } = shape;
}
