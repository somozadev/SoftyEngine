namespace SoftyEngine.Tests;

/// <summary>A fresh scene with a physics world (1200x800) and helpers to spawn bodies. Nothing is shared between
/// instances, so tests can run in parallel.</summary>
public sealed class TestWorld
{
    public const float Width = 1200, Height = 800;
    public const float Dt = 1 / 60f;
    public const float SoftSize = 100f;
    public const float RigidSize = 60.3f;

    public TestWorld()
    {
        Physics = Scene.AddSystem(new PhysicsWorld(new PhysicsSettings { WorldSize = new Vector2f(Width, Height) }));
    }

    public Scene Scene { get; } = new();
    public PhysicsWorld Physics { get; }
    public PhysicsSettings Settings => Physics.Settings;

    public RigidBody Rigid(float x, float y, BodyShape shape) =>
        Spawn(x, y).Add(new RigidBody(shape, RigidSize));

    public SoftBody Soft(float x, float y, BodyShape shape) =>
        Spawn(x, y).Add(new SoftBody(shape, SoftSize));

    public DistanceJoint Join(JointAnchor a, JointAnchor b) => DistanceJoint.Connect(a, b);

    public void Step(int steps = 1, Action<int>? afterEachStep = null)
    {
        for (int i = 0; i < steps; i++)
        {
            Scene.FixedUpdate(Dt);
            afterEachStep?.Invoke(i);
        }
    }

    public void Run(float seconds, Action<int>? afterEachStep = null) => Step((int)(seconds / Dt), afterEachStep);

    private Entity Spawn(float x, float y)
    {
        var entity = Scene.CreateEntity();
        entity.Add(new Transform(new Vector2f(x, y)));
        return entity;
    }
}

/// <summary>Geometry used by the assertions (independent from the engine's own collision code).</summary>
public static class Geo
{
    public static bool Inside(Vector2f p, IReadOnlyList<Vector2f> polygon)
    {
        bool inside = false;
        for (int i = 0, j = polygon.Count - 1; i < polygon.Count; j = i++)
        {
            var a = polygon[i];
            var b = polygon[j];
            if ((a.Y > p.Y) != (b.Y > p.Y) && p.X < (b.X - a.X) * (p.Y - a.Y) / (b.Y - a.Y) + a.X)
                inside = !inside;
        }

        return inside;
    }

    public static float DistanceToOutline(Vector2f p, IReadOnlyList<Vector2f> polygon)
    {
        float best = float.MaxValue;
        for (int i = 0; i < polygon.Count; i++)
        {
            var a = polygon[i];
            var s = polygon[(i + 1) % polygon.Count] - a;
            float t = Math.Clamp(Vector2Utils.Dot(p - a, s) / Vector2Utils.SqrMagnitude(s), 0, 1);
            best = MathF.Min(best, Vector2Utils.Distance(a + s * t, p));
        }

        return best;
    }

    /// <summary>How deep <paramref name="p"/> is inside the polygon (0 if outside).</summary>
    public static float Penetration(Vector2f p, IReadOnlyList<Vector2f> polygon) =>
        Inside(p, polygon) ? DistanceToOutline(p, polygon) : 0;

    public static float SignedArea(IReadOnlyList<Vector2f> polygon)
    {
        float area = 0;
        for (int i = 0; i < polygon.Count; i++)
            area += Vector2Utils.Cross(polygon[i], polygon[(i + 1) % polygon.Count]);
        return area / 2;
    }

    public static Vector2f[] Outline(this SoftBody body) => body.Hull.Select(p => p.Position).ToArray();

    public static Vector2f[] Outline(this RigidBody body)
    {
        body.UpdateWorldGeometry();
        return body.WorldVertices.ToArray();
    }

    public static float AngleFromFlatDegrees(float radians)
    {
        float degrees = radians * 180 / MathF.PI;
        float off = ((degrees % 90) + 90) % 90;
        return MathF.Min(off, 90 - off);
    }
}
