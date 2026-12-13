using SFML.System;
using SoftyEngine.Core;
using SoftyEngine.Maths;
using SoftyEngine.Physics.Bodies;
using SoftyEngine.Physics.Collision;
using SoftyEngine.Physics.Joints;

namespace SoftyEngine.Physics;

/// <summary>
/// The physics simulation of a scene: add it as a system and give entities a <see cref="Transform"/> plus a
/// <see cref="RigidBody"/> or <see cref="SoftBody"/>. Each fixed step integrates forces, resolves collisions,
/// solves joints and writes the result back to the transforms, always in that order.
/// </summary>
public sealed class PhysicsWorld : SceneSystem
{
    private readonly Integrator _integrator;
    private readonly CollisionPipeline _collisions;

    public PhysicsWorld(PhysicsSettings? settings = null)
    {
        Settings = settings ?? new PhysicsSettings();
        _integrator = new Integrator(Settings);
        _collisions = new CollisionPipeline(Settings);
    }

    public PhysicsSettings Settings { get; }

    public IReadOnlyList<PhysicsBody> Bodies => Scene.GetComponents<PhysicsBody>();
    public IReadOnlyList<DistanceJoint> Joints => Scene.GetComponents<DistanceJoint>();

    public override void FixedUpdate(float fixedDeltaTime)
    {
        _integrator.Step(Scene, fixedDeltaTime);
        _collisions.Step(Scene, fixedDeltaTime);
        SolveJoints();

        foreach (var body in Bodies)
            body.SyncTransform();
    }

    /// <summary>
    /// Pushes everything within <paramref name="radius"/> away from <paramref name="center"/>: a velocity change
    /// of <paramref name="speed"/> at the centre, fading to zero at the radius (the same for light and heavy bodies).
    /// </summary>
    public void ApplyRadialPush(Vector2f center, float speed, float radius)
    {
        Vector2f PushAt(Vector2f position)
        {
            var direction = position - center;
            float distance = Vector2Utils.Magnitude(direction);
            if (distance > radius) return new Vector2f(0, 0);
            return speed * (1 - distance / radius) * Vector2Utils.Normalize(direction);
        }

        foreach (var soft in Scene.GetComponents<SoftBody>())
        foreach (var point in soft.Points)
            point.Velocity += PushAt(point.Position);

        foreach (var rigid in Scene.GetComponents<RigidBody>())
            rigid.Velocity += PushAt(rigid.Position);
    }

    /// <summary>Topmost (most recently created) body under <paramref name="point"/>, or null.</summary>
    public PhysicsBody? FindBodyAt(Vector2f point)
    {
        var bodies = Bodies;
        for (int i = bodies.Count - 1; i >= 0; i--)
        {
            if (bodies[i].ContainsPoint(point)) return bodies[i];
        }

        return null;
    }

    private void SolveJoints()
    {
        // A joint whose body was destroyed is removed (it would otherwise keep pulling on a dead body).
        foreach (var joint in Joints.Where(j => j.IsBroken).ToList())
            joint.Entity.Remove(joint);

        var joints = Joints;
        for (int i = 0; i < Settings.JointIterations; i++)
        {
            foreach (var joint in joints)
                joint.Solve();
        }
    }
}
