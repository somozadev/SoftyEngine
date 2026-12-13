using SFML.System;
using SoftyEngine.Maths;

namespace SoftyEngine.Physics.Bodies;

/// <summary>
/// A body that never deforms: a circle or a convex polygon with mass, moment of inertia and rotation.
/// Polygon vertices are stored relative to the centre of mass, which is what the body rotates around.
/// </summary>
public sealed class RigidBody : PhysicsBody
{
    /// <summary>Mass per square pixel: a 60px-radius circle weighs ~4.5, about the same as a soft body.</summary>
    public const float DefaultDensity = 1f / 2500f;

    private const int PolygonSides = 5;

    /// <param name="size">Radius for circles and polygons, side length for squares and triangles.</param>
    public RigidBody(BodyShape shape, float size, float density = DefaultDensity)
    {
        Shape = shape;
        Size = size;

        if (shape == BodyShape.Circle)
        {
            Radius = size;
            Area = MathF.PI * Radius * Radius;
            Mass = Area * density;
            Inertia = 0.5f * Mass * Radius * Radius;
            return;
        }

        var vertices = BuildPolygon(shape, size);
        ComputePolygonMassProperties(vertices, out var centroid, out float area, out float inertiaPerMass);
        for (int i = 0; i < vertices.Length; i++)
            vertices[i] -= centroid;

        LocalVertices = vertices;
        WorldVertices = new Vector2f[vertices.Length];
        WorldNormals = new Vector2f[vertices.Length];
        Area = area;
        Mass = area * density;
        Inertia = Mass * inertiaPerMass;
        Radius = vertices.Max(Vector2Utils.Magnitude);
    }

    public BodyShape Shape { get; }
    public float Size { get; }
    public bool IsCircle => Shape == BodyShape.Circle;

    /// <summary>Circle radius, or for polygons the distance to the farthest vertex.</summary>
    public float Radius { get; }

    public float Area { get; }
    public float Mass { get; }
    public float Inertia { get; }

    /// <summary>Centre of mass in world space.</summary>
    public Vector2f Position { get; set; }

    /// <summary>Rotation in radians.</summary>
    public float Angle { get; set; }

    public Vector2f Velocity { get; set; }
    public float AngularVelocity { get; set; }

    /// <summary>Vertices relative to the centre of mass (empty for circles).</summary>
    public IReadOnlyList<Vector2f> LocalVertices { get; } = Array.Empty<Vector2f>();

    /// <summary>Vertices in world space, valid after <see cref="UpdateWorldGeometry"/>.</summary>
    public Vector2f[] WorldVertices { get; } = Array.Empty<Vector2f>();

    /// <summary>Outward normal of the edge WorldVertices[i] → WorldVertices[i + 1].</summary>
    public Vector2f[] WorldNormals { get; } = Array.Empty<Vector2f>();

    protected internal override void OnAttach()
    {
        base.OnAttach();
        Position = Transform.GlobalPosition;
        Angle = Transform.GlobalRotation;
        UpdateWorldGeometry();
    }

    internal override void SyncTransform()
    {
        Transform.GlobalPosition = Position;
        Transform.GlobalRotation = Angle;
    }

    /// <summary>Recomputes <see cref="WorldVertices"/> and <see cref="WorldNormals"/> from position and angle.</summary>
    public void UpdateWorldGeometry()
    {
        if (IsCircle) return;

        int count = LocalVertices.Count;
        for (int i = 0; i < count; i++)
            WorldVertices[i] = Position + Vector2Utils.Rotate(LocalVertices[i], Angle);

        for (int i = 0; i < count; i++)
        {
            var a = WorldVertices[i];
            var b = WorldVertices[(i + 1) % count];
            var normal = Vector2Utils.Normalize(Vector2Utils.Perpendicular(b - a));
            // Make it point away from the centre regardless of the vertex winding.
            if (Vector2Utils.Dot(normal, (a + b) / 2f - Position) < 0)
                normal = -normal;
            WorldNormals[i] = normal;
        }
    }

    /// <summary>Velocity of the material at <paramref name="worldPoint"/> (includes the spin).</summary>
    public Vector2f VelocityAt(Vector2f worldPoint)
    {
        var arm = worldPoint - Position;
        return Velocity + new Vector2f(-AngularVelocity * arm.Y, AngularVelocity * arm.X);
    }

    public override bool ContainsPoint(Vector2f point)
    {
        if (IsCircle) return Vector2Utils.Distance(point, Position) <= Radius;

        UpdateWorldGeometry();
        for (int i = 0; i < WorldVertices.Length; i++)
            if (Vector2Utils.Dot(WorldNormals[i], point - WorldVertices[i]) > 0) return false;
        return true;
    }

    internal override void UpdateBounds(float margin) =>
        Bounds = BoundingBox.FromCenter(Position, new Vector2f(Radius + margin, Radius + margin));

    private static Vector2f[] BuildPolygon(BodyShape shape, float size)
    {
        float half = size / 2;
        switch (shape)
        {
            case BodyShape.Square:
                return [new(-half, -half), new(half, -half), new(half, half), new(-half, half)];
            case BodyShape.Triangle:
                return [new(0, -half), new(half, half), new(-half, half)];
            case BodyShape.Polygon:
                var vertices = new Vector2f[PolygonSides];
                for (int i = 0; i < PolygonSides; i++)
                {
                    float angle = i * 2 * MathF.PI / PolygonSides;
                    vertices[i] = new Vector2f(size * MathF.Cos(angle), size * MathF.Sin(angle));
                }

                return vertices;
            default:
                throw new ArgumentOutOfRangeException(nameof(shape), shape, null);
        }
    }

    /// <summary>Area, centroid and moment of inertia per unit mass (about the centroid) of a simple polygon.</summary>
    private static void ComputePolygonMassProperties(Vector2f[] vertices, out Vector2f centroid, out float area,
        out float inertiaPerMass)
    {
        float signedArea = 0;
        var c = new Vector2f(0, 0);
        for (int i = 0; i < vertices.Length; i++)
        {
            var a = vertices[i];
            var b = vertices[(i + 1) % vertices.Length];
            float cross = Vector2Utils.Cross(a, b);
            signedArea += cross;
            c += (a + b) * cross;
        }

        signedArea *= 0.5f;
        centroid = c / (6f * signedArea);
        area = MathF.Abs(signedArea);

        float numerator = 0, denominator = 0;
        for (int i = 0; i < vertices.Length; i++)
        {
            var a = vertices[i] - centroid;
            var b = vertices[(i + 1) % vertices.Length] - centroid;
            float cross = MathF.Abs(Vector2Utils.Cross(a, b));
            numerator += cross * (Vector2Utils.Dot(a, a) + Vector2Utils.Dot(a, b) + Vector2Utils.Dot(b, b));
            denominator += cross;
        }

        inertiaPerMass = numerator / (6f * denominator);
    }
}
