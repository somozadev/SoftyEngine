using SFML.System;
using SoftyEngine.Core;
using SoftyEngine.Maths;
using SoftyEngine.Physics.Bodies;

namespace SoftyEngine.Physics;

/// <summary>Applies forces (gravity, springs, shape matching) and advances every body one time step.</summary>
internal sealed class Integrator(PhysicsSettings settings)
{
    private const float MinSpringLength = 1e-4f;

    public void Step(Scene scene, float dt)
    {
        foreach (var soft in scene.GetComponents<SoftBody>())
            StepSoftBody(soft, dt);

        foreach (var rigid in scene.GetComponents<RigidBody>())
        {
            rigid.Velocity += settings.Gravity * dt;
            rigid.Position += rigid.Velocity * dt;
            rigid.Angle += rigid.AngularVelocity * dt;
            // Kept inside the world by the WorldBoundsCollider (with rotation and friction).
        }
    }

    private void StepSoftBody(SoftBody body, float dt)
    {
        foreach (var point in body.Points)
            point.Acceleration += settings.Gravity;
        ApplySpringForces(body);
        ApplyShapeMatching(body);

        foreach (var point in body.Points)
        {
            point.Velocity += point.Acceleration * dt;
            point.Position += point.Velocity * dt;
            point.Acceleration = new Vector2f(0, 0);
            ClampToWorld(point);
        }
    }

    private static void ApplySpringForces(SoftBody body)
    {
        foreach (var spring in body.Springs)
        {
            var direction = spring.B.Position - spring.A.Position;
            float length = Vector2Utils.Magnitude(direction);
            if (length <= MinSpringLength) continue;
            direction /= length;

            float stretch = spring.Stiffness * (length - spring.RestLength);
            float damping = spring.Damping * Vector2Utils.Dot(spring.B.Velocity - spring.A.Velocity, direction);
            var force = (stretch + damping) * direction;
            spring.A.AddForce(force);
            spring.B.AddForce(-force);
        }
    }

    /// <summary>
    /// Pulls every vertex towards its place in the rest shape, rotated by the body's current best-fit angle.
    /// The damping only acts on motion relative to the body as a whole, so it calms wobbling without slowing
    /// the fall or the spin.
    /// </summary>
    private static void ApplyShapeMatching(SoftBody body)
    {
        var points = body.Points;
        if (body.ShapeStiffness <= 0) return;

        var centroid = body.Position;
        float angle = body.UpdateAngle();
        var averageVelocity = body.AverageVelocity;

        for (int i = 0; i < points.Count; i++)
        {
            var target = centroid + Vector2Utils.Rotate(body.RestShape[i], angle);
            var force = (target - points[i].Position) * body.ShapeStiffness
                        - (points[i].Velocity - averageVelocity) * body.ShapeDamping;
            points[i].AddForce(force);
        }
    }

    private void ClampToWorld(PointMass point)
    {
        var position = point.Position;
        var velocity = point.Velocity;
        var size = settings.WorldSize;

        if (position.X < 0) (position.X, velocity.X) = (0, 0);
        else if (position.X > size.X) (position.X, velocity.X) = (size.X, 0);

        if (position.Y < 0) (position.Y, velocity.Y) = (0, 0);
        else if (position.Y > size.Y) (position.Y, velocity.Y) = (size.Y, 0);

        point.Position = position;
        point.Velocity = velocity;
    }
}
