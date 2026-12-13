using SFML.System;
using SoftyEngine.Maths;
using SoftyEngine.Physics.Collision;

namespace SoftyEngine.Physics.Bodies;

/// <summary>
/// A deformable body: point masses held together by springs, plus shape matching (every vertex is pulled
/// towards where it would be if the body kept its rest shape, rotated by <see cref="Angle"/>). Shape matching
/// gives the body a proper rotation and stops it collapsing or turning inside out after a violent hit.
/// </summary>
public sealed class SoftBody : PhysicsBody
{
    public const float DefaultShapeStiffness = 40f;
    public const float DefaultShapeDamping = 1.5f;

    private readonly SoftBodyDefinition _definition;
    private readonly List<PointMass> _points = new();
    private readonly List<Spring> _springs = new();
    private readonly List<PointMass> _hull = new();

    public SoftBody(SoftBodyDefinition definition)
    {
        _definition = definition;
    }

    /// <param name="size">Radius for circles, triangles and polygons; side length for squares.</param>
    public SoftBody(BodyShape shape, float size) : this(SoftBodyDefinition.Create(shape, size))
    {
        Shape = shape;
    }

    /// <summary>The default shape it was built from, or null for a custom definition.</summary>
    public BodyShape? Shape { get; }

    public IReadOnlyList<PointMass> Points => _points;
    public IReadOnlyList<Spring> Springs => _springs;

    /// <summary>Outline vertices in perimeter order; used for collisions.</summary>
    public IReadOnlyList<PointMass> Hull => _hull;

    /// <summary>Strength of the pull towards the rest shape (0 = springs only).</summary>
    public float ShapeStiffness { get; set; } = DefaultShapeStiffness;

    /// <summary>Damps wobbling (motion relative to the body as a whole), not the fall or the spin.</summary>
    public float ShapeDamping { get; set; } = DefaultShapeDamping;

    /// <summary>Offset of every vertex from the centroid in the rest shape.</summary>
    public IReadOnlyList<Vector2f> RestShape { get; private set; } = Array.Empty<Vector2f>();

    /// <summary>Centroid of the vertices.</summary>
    public Vector2f Position
    {
        get
        {
            var sum = new Vector2f(0, 0);
            foreach (var point in _points) sum += point.Position;
            return _points.Count > 0 ? sum / _points.Count : sum;
        }
    }

    /// <summary>Rotation relative to the rest shape in radians, as of the last <see cref="UpdateAngle"/>.</summary>
    public float Angle { get; private set; }

    public Vector2f AverageVelocity
    {
        get
        {
            var sum = new Vector2f(0, 0);
            foreach (var point in _points) sum += point.Velocity;
            return _points.Count > 0 ? sum / _points.Count : sum;
        }
    }

    protected internal override void OnAttach()
    {
        base.OnAttach();
        var origin = Transform.GlobalPosition;
        foreach (var offset in _definition.Vertices)
            _points.Add(new PointMass(this, _definition.VertexMass, origin + offset));
        foreach (var s in _definition.Springs)
        {
            var a = _points[s.A];
            var b = _points[s.B];
            _springs.Add(new Spring(a, b, Vector2Utils.Distance(a.Position, b.Position), s.Stiffness, s.Damping));
        }

        foreach (int index in _definition.Hull)
            _hull.Add(_points[index]);

        var centroid = Position;
        RestShape = _points.Select(p => p.Position - centroid).ToArray();
    }

    /// <summary>
    /// Best-fit rotation from the rest shape to the current vertex positions (2D shape matching:
    /// angle = atan2(Σ rest × current, Σ rest · current), both relative to their centroids).
    /// </summary>
    public float UpdateAngle()
    {
        var centroid = Position;
        float sumCross = 0, sumDot = 0;
        for (int i = 0; i < _points.Count; i++)
        {
            var current = _points[i].Position - centroid;
            sumCross += Vector2Utils.Cross(RestShape[i], current);
            sumDot += Vector2Utils.Dot(RestShape[i], current);
        }

        Angle = MathF.Atan2(sumCross, sumDot);
        return Angle;
    }

    /// <summary>Is <paramref name="point"/> inside the outline (works for the concave outlines of a deformed body).</summary>
    public override bool ContainsPoint(Vector2f point) => ContactGeometry.PointInPolygon(point, _hull);

    public PointMass NearestPoint(Vector2f position) =>
        _points.MinBy(p => Vector2Utils.SqrMagnitude(p.Position - position))!;

    internal override void UpdateBounds(float margin)
    {
        var min = new Vector2f(float.MaxValue, float.MaxValue);
        var max = new Vector2f(float.MinValue, float.MinValue);
        foreach (var point in _points)
        {
            var p = point.Position;
            min = new Vector2f(MathF.Min(min.X, p.X), MathF.Min(min.Y, p.Y));
            max = new Vector2f(MathF.Max(max.X, p.X), MathF.Max(max.Y, p.Y));
        }

        Bounds = new BoundingBox(min, max).Expanded(margin);
    }

    internal override void SyncTransform()
    {
        Transform.GlobalPosition = Position;
        Transform.GlobalRotation = Angle;
    }
}
