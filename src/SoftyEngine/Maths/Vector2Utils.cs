using SFML.System;

namespace SoftyEngine.Maths;

/// <summary>Vector helpers missing from SFML's <see cref="Vector2f"/>.</summary>
public static class Vector2Utils
{
    public static float Dot(Vector2f a, Vector2f b) => a.X * b.X + a.Y * b.Y;

    /// <summary>2D cross product (the z component of the 3D one).</summary>
    public static float Cross(Vector2f a, Vector2f b) => a.X * b.Y - a.Y * b.X;

    public static float SqrMagnitude(Vector2f v) => v.X * v.X + v.Y * v.Y;

    public static float Magnitude(Vector2f v) => MathF.Sqrt(SqrMagnitude(v));

    public static float Distance(Vector2f a, Vector2f b) => Magnitude(b - a);

    /// <summary>Unit vector in the direction of <paramref name="v"/>, or zero for a zero vector.</summary>
    public static Vector2f Normalize(Vector2f v)
    {
        float length = Magnitude(v);
        return length > 1e-5f ? v / length : new Vector2f(0, 0);
    }

    /// <summary><paramref name="v"/> rotated 90° counter-clockwise (in a y-up frame).</summary>
    public static Vector2f Perpendicular(Vector2f v) => new(-v.Y, v.X);

    /// <summary><paramref name="v"/> rotated by <paramref name="angle"/> radians.</summary>
    public static Vector2f Rotate(Vector2f v, float angle)
    {
        float cos = MathF.Cos(angle), sin = MathF.Sin(angle);
        return new Vector2f(v.X * cos - v.Y * sin, v.X * sin + v.Y * cos);
    }
}
