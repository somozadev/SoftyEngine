using SFML.System;
using SoftyEngine.Maths;
using SoftyEngine.Physics.Bodies;

namespace SoftyEngine.Physics.Collision.Narrowphase;

/// <summary>
/// Keeps rigid bodies inside the world rectangle with bounce, friction and torque. (Soft-body vertices are
/// simply clamped by the integrator.)
/// </summary>
internal sealed class WorldBoundsCollider(ContactSolver solver, PhysicsSettings settings)
{
    public void Collide(RigidBody rigid)
    {
        var size = settings.WorldSize;
        Span<(Vector2f normal, float limit)> walls =
        [
            (new Vector2f(1, 0), 0), // left: x >= 0
            (new Vector2f(-1, 0), -size.X), // right: -x >= -width
            (new Vector2f(0, 1), 0), // top
            (new Vector2f(0, -1), -size.Y) // bottom
        ];

        foreach (var (normal, limit) in walls)
        {
            if (rigid.IsCircle)
            {
                var contact = rigid.Position - normal * rigid.Radius;
                float depth = limit - Vector2Utils.Dot(normal, contact);
                if (depth > 0)
                    solver.Resolve(ContactSide.Static, ContactSide.Rigid(rigid, contact), normal, depth);
                continue;
            }

            rigid.UpdateWorldGeometry();
            var touching = rigid.WorldVertices.Where(v => limit - Vector2Utils.Dot(normal, v) > 0).ToArray();
            if (touching.Length == 0) continue;

            float maxDepth = touching.Max(v => limit - Vector2Utils.Dot(normal, v));
            solver.Separate(ContactSide.Static, ContactSide.Rigid(rigid, touching[0]), normal, maxDepth);
            solver.ApplyManifoldImpulse(touching.Select(_ => ContactSide.Static).ToArray(),
                touching.Select(v => ContactSide.Rigid(rigid, v)).ToArray(), normal);
        }
    }
}
