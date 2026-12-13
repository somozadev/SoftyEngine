using SFML.System;

namespace SoftyEngine.Physics.Bodies;

/// <summary>Spring between two vertices of a <see cref="SoftBodyDefinition"/>, by index.</summary>
public readonly record struct SpringDefinition(int A, int B, float Stiffness, float Damping);

/// <summary>
/// The layout of a soft body: vertex offsets from the spawn point, springs between them and the outline
/// (hull) used for collisions. <see cref="Create"/> builds the default shapes.
/// </summary>
public sealed class SoftBodyDefinition
{
    private const int CircleVertices = 8;
    private const int PolygonSides = 5;

    public SoftBodyDefinition(IReadOnlyList<Vector2f> vertices, IReadOnlyList<SpringDefinition> springs,
        IReadOnlyList<int>? hull = null, float vertexMass = 1f)
    {
        Vertices = vertices;
        Springs = springs;
        Hull = hull ?? Enumerable.Range(0, vertices.Count).ToArray();
        VertexMass = vertexMass;
    }

    public IReadOnlyList<Vector2f> Vertices { get; }
    public IReadOnlyList<SpringDefinition> Springs { get; }

    /// <summary>Vertex indices in perimeter order (no internal diagonals).</summary>
    public IReadOnlyList<int> Hull { get; }

    public float VertexMass { get; }

    /// <param name="size">Radius for circles, triangles and polygons; side length for squares.</param>
    public static SoftBodyDefinition Create(BodyShape shape, float size) => shape switch
    {
        BodyShape.Circle => Circle(size),
        BodyShape.Square => Square(size),
        BodyShape.Triangle => Triangle(size),
        BodyShape.Polygon => Polygon(size),
        _ => throw new ArgumentOutOfRangeException(nameof(shape), shape, null)
    };

    private static SoftBodyDefinition Circle(float radius)
    {
        const float k = 150f, damping = 1f;
        var springs = Ring(CircleVertices, k, damping);
        // Cross-bracing to three vertices further along the ring (some pairs appear twice, which simply
        // makes those links stiffer; kept as tuned).
        for (int i = 0; i < CircleVertices; i++)
        for (int j = 1; j <= 3; j++)
            springs.Add(new SpringDefinition(i, (i + j * (CircleVertices / 3)) % CircleVertices, k, damping));

        return new SoftBodyDefinition(RegularPolygon(CircleVertices, radius), springs);
    }

    private static SoftBodyDefinition Square(float side)
    {
        const float k = 125f, damping = 2.5f;
        float h = side / 2;
        // Stored TL, TR, BL, BR (the order the springs were tuned with); the perimeter is TL, TR, BR, BL.
        Vector2f[] vertices = [new(-h, -h), new(h, -h), new(-h, h), new(h, h)];
        SpringDefinition[] springs =
        [
            new(0, 1, k, damping), new(1, 3, k, damping), new(3, 2, k, damping),
            new(3, 0, k, damping), new(0, 2, k, damping), new(2, 1, k, damping)
        ];
        return new SoftBodyDefinition(vertices, springs, hull: [0, 1, 3, 2]);
    }

    private static SoftBodyDefinition Triangle(float radius) =>
        new(RegularPolygon(3, radius), Ring(3, 110f, 1f));

    private static SoftBodyDefinition Polygon(float radius)
    {
        const float k = 110f, damping = 1f;
        var springs = Ring(PolygonSides, k, damping);
        // Every vertex linked to every other one (with some duplicates, kept as tuned).
        int step = Math.Max(PolygonSides / 6, 1);
        for (int i = 0; i < PolygonSides; i++)
        for (int j = 1; j <= 6; j++)
        {
            int target = (i + j * step) % PolygonSides;
            if (target != i) springs.Add(new SpringDefinition(i, target, k, damping));
        }

        return new SoftBodyDefinition(RegularPolygon(PolygonSides, radius), springs);
    }

    private static Vector2f[] RegularPolygon(int count, float radius)
    {
        var vertices = new Vector2f[count];
        for (int i = 0; i < count; i++)
        {
            float angle = i * 2 * MathF.PI / count;
            vertices[i] = new Vector2f(radius * MathF.Cos(angle), radius * MathF.Sin(angle));
        }

        return vertices;
    }

    private static List<SpringDefinition> Ring(int count, float stiffness, float damping) =>
        Enumerable.Range(0, count).Select(i => new SpringDefinition(i, (i + 1) % count, stiffness, damping)).ToList();
}
