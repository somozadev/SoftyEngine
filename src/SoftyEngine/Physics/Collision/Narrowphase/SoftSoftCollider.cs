using SFML.System;
using SoftyEngine.Physics.Bodies;

namespace SoftyEngine.Physics.Collision.Narrowphase;

/// <summary>Soft vs soft: keeps the vertices of each body outside the other's outline.</summary>
internal sealed class SoftSoftCollider(ContactSolver solver)
{
    /// <summary>
    /// Thickness of soft-body vertices against other soft bodies: contact starts this far before the outlines
    /// touch. Without it two bodies that meet exactly corner on corner (e.g. spawned at the same x) only make
    /// contact once already overlapping, the corners keep swapping "inside" status and the bodies merge.
    /// </summary>
    private const float Skin = 2f;

    public void Collide(SoftBody a, SoftBody b, float dt)
    {
        PushVerticesOut(a, b, dt);
        PushVerticesOut(b, a, dt);
    }

    /// <summary>Keeps every vertex of <paramref name="soft"/> at least <see cref="Skin"/> outside
    /// <paramref name="other"/>'s outline.</summary>
    private void PushVerticesOut(SoftBody soft, SoftBody other, float dt)
    {
        var hull = other.Hull;
        if (hull.Count < 3) return;
        var otherVelocity = other.AverageVelocity;

        foreach (var point in soft.Points)
        {
            int edge;
            float t, distance, depth;
            Vector2f closest, normal;
            if (ContactGeometry.PointInPolygon(point.Position, hull))
            {
                if (!ContactGeometry.EntryEdge(hull, point.Position, point.Velocity - otherVelocity, dt, out edge,
                        out t, out closest, out distance))
                    continue;
                // Leave the body back through the edge it came in through.
                normal = (closest - point.Position) / distance;
                depth = distance + Skin;
            }
            else
            {
                if (!ContactGeometry.ClosestEdge(hull, point.Position, out edge, out t, out closest, out distance) ||
                    distance >= Skin)
                    continue;
                normal = (point.Position - closest) / distance;
                depth = Skin - distance;
            }

            solver.Resolve(ContactSide.Edge(hull, edge, t), ContactSide.Vertex(point), normal, depth);
        }
    }
}
