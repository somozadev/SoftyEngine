using SFML.System;

namespace SoftyEngine.Maths;

/// <summary>Axis-aligned bounding box.</summary>
public readonly record struct BoundingBox(Vector2f Min, Vector2f Max)
{
    public static BoundingBox FromCenter(Vector2f center, Vector2f halfExtent) => new(center - halfExtent, center + halfExtent);

    public BoundingBox Expanded(float margin) => new(Min - new Vector2f(margin, margin), Max + new Vector2f(margin, margin));

    public bool Intersects(BoundingBox other) =>
        Min.X <= other.Max.X && Max.X >= other.Min.X && Min.Y <= other.Max.Y && Max.Y >= other.Min.Y;
}
