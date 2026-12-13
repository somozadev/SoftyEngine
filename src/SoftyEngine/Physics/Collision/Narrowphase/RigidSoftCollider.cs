using SFML.System;
using SoftyEngine.Maths;
using SoftyEngine.Physics.Bodies;

namespace SoftyEngine.Physics.Collision.Narrowphase;

/// <summary>
/// Rigid vs soft, in both directions: soft vertices inside the rigid shape, and the rigid shape (its centre for
/// circles, its corners for polygons) inside the soft outline.
/// </summary>
internal sealed class RigidSoftCollider(ContactSolver solver)
{
    public void Collide(RigidBody rigid, SoftBody soft, float dt)
    {
        rigid.UpdateWorldGeometry();
        PushSoftVerticesOut(rigid, soft);

        if (soft.Hull.Count < 3) return;
        if (rigid.IsCircle) PushCircleOut(rigid, soft, dt);
        else PushPolygonOut(rigid, soft, dt);
    }

    private void PushSoftVerticesOut(RigidBody rigid, SoftBody soft)
    {
        foreach (var point in soft.Points)
        {
            if (rigid.IsCircle)
            {
                var offset = point.Position - rigid.Position;
                float distance = Vector2Utils.Magnitude(offset);
                if (distance >= rigid.Radius) continue;
                var normal = distance > ContactGeometry.Epsilon ? offset / distance : new Vector2f(0, -1);
                var surface = rigid.Position + normal * rigid.Radius;
                solver.Resolve(ContactSide.Rigid(rigid, surface), ContactSide.Vertex(point), normal,
                    rigid.Radius - distance);
            }
            else
            {
                rigid.UpdateWorldGeometry();
                if (!ContactGeometry.PenetrationIntoPolygon(rigid, point.Position, out var normal, out float depth))
                    continue;
                var surface = point.Position + normal * depth;
                solver.Resolve(ContactSide.Rigid(rigid, surface), ContactSide.Vertex(point), normal, depth);
            }
        }
    }

    private void PushCircleOut(RigidBody circle, SoftBody soft, float dt)
    {
        var hull = soft.Hull;
        var center = circle.Position;
        float radius = circle.Radius;

        if (ContactGeometry.PointInPolygon(center, hull))
        {
            if (!ContactGeometry.EntryEdge(hull, center, circle.Velocity - soft.AverageVelocity, dt, out int edge,
                    out float t, out var closest, out float distance))
                return;
            var normal = (closest - center) / distance;
            solver.Resolve(ContactSide.Edge(hull, edge, t), ContactSide.Rigid(circle, closest), normal,
                distance + radius);
            return;
        }

        for (int i = 0; i < hull.Count; i++)
        {
            var closest = ContactGeometry.ClosestPointOnSegment(center, hull[i].Position,
                hull[(i + 1) % hull.Count].Position, out float t);
            var offset = center - closest;
            float distance = Vector2Utils.Magnitude(offset);
            if (distance >= radius || distance < ContactGeometry.Epsilon) continue;
            solver.Resolve(ContactSide.Edge(hull, i, t), ContactSide.Rigid(circle, closest), offset / distance,
                radius - distance);
        }
    }

    private void PushPolygonOut(RigidBody polygon, SoftBody soft, float dt)
    {
        var hull = soft.Hull;
        polygon.UpdateWorldGeometry();
        var softVelocity = soft.AverageVelocity;
        // Copy: resolving a contact moves the body, which would change the array while iterating it.
        foreach (var vertex in polygon.WorldVertices.ToArray())
        {
            if (!ContactGeometry.PointInPolygon(vertex, hull)) continue;
            if (!ContactGeometry.EntryEdge(hull, vertex, polygon.VelocityAt(vertex) - softVelocity, dt, out int edge,
                    out float t, out var closest, out float distance))
                continue;
            var normal = (closest - vertex) / distance;
            solver.Resolve(ContactSide.Edge(hull, edge, t), ContactSide.Rigid(polygon, vertex), normal, distance);
        }
    }
}
