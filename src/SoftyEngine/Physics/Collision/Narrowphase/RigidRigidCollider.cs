using SFML.System;
using SoftyEngine.Maths;
using SoftyEngine.Physics.Bodies;

namespace SoftyEngine.Physics.Collision.Narrowphase;

/// <summary>Rigid vs rigid: circle-circle, polygon-circle and polygon-polygon (SAT with clipping).</summary>
internal sealed class RigidRigidCollider(ContactSolver solver)
{
    public void Collide(RigidBody a, RigidBody b)
    {
        if (a.IsCircle && b.IsCircle) CircleCircle(a, b);
        else if (!a.IsCircle && b.IsCircle) PolygonCircle(a, b);
        else if (a.IsCircle && !b.IsCircle) PolygonCircle(b, a);
        else PolygonPolygon(a, b);
    }

    private void CircleCircle(RigidBody a, RigidBody b)
    {
        var offset = b.Position - a.Position;
        float distance = Vector2Utils.Magnitude(offset);
        float radii = a.Radius + b.Radius;
        if (distance >= radii) return;

        var normal = distance > ContactGeometry.Epsilon ? offset / distance : new Vector2f(0, -1);
        var contact = a.Position + normal * a.Radius;
        solver.Resolve(ContactSide.Rigid(a, contact), ContactSide.Rigid(b, contact), normal, radii - distance);
    }

    private void PolygonCircle(RigidBody polygon, RigidBody circle)
    {
        polygon.UpdateWorldGeometry();
        var vertices = polygon.WorldVertices;
        var center = circle.Position;

        // Closest point on the polygon outline to the circle centre.
        float bestDistSq = float.MaxValue;
        var closest = default(Vector2f);
        for (int i = 0; i < vertices.Length; i++)
        {
            var candidate = ContactGeometry.ClosestPointOnSegment(center, vertices[i],
                vertices[(i + 1) % vertices.Length], out _);
            float distSq = Vector2Utils.SqrMagnitude(center - candidate);
            if (distSq < bestDistSq)
            {
                bestDistSq = distSq;
                closest = candidate;
            }
        }

        float distance = MathF.Sqrt(bestDistSq);
        bool inside = ContactGeometry.PenetrationIntoPolygon(polygon, center, out var insideNormal, out _);

        Vector2f normal;
        float depth;
        if (inside)
        {
            normal = distance > ContactGeometry.Epsilon ? (closest - center) / distance : insideNormal;
            depth = circle.Radius + distance;
        }
        else
        {
            if (distance >= circle.Radius || distance < ContactGeometry.Epsilon) return;
            normal = (center - closest) / distance;
            depth = circle.Radius - distance;
        }

        solver.Resolve(ContactSide.Rigid(polygon, closest), ContactSide.Rigid(circle, closest), normal, depth);
    }

    /// <summary>
    /// Separating Axis Theorem. The face with the least penetration is the reference face; the most opposed
    /// face of the other polygon (incident face) is clipped against it to get up to two contact points, which is
    /// what produces realistic torque (e.g. a box landing on a corner tips over).
    /// </summary>
    private void PolygonPolygon(RigidBody a, RigidBody b)
    {
        a.UpdateWorldGeometry();
        b.UpdateWorldGeometry();

        float separationA = MaxSeparation(a, b, out int edgeA);
        if (separationA > 0) return;
        float separationB = MaxSeparation(b, a, out int edgeB);
        if (separationB > 0) return;

        // Bias towards A so the choice doesn't flicker between frames when both are almost equal.
        bool referenceIsA = separationA >= separationB - 0.1f;
        var reference = referenceIsA ? a : b;
        var incident = referenceIsA ? b : a;
        int referenceEdge = referenceIsA ? edgeA : edgeB;

        var refVertices = reference.WorldVertices;
        var refNormal = reference.WorldNormals[referenceEdge];
        var r1 = refVertices[referenceEdge];
        var r2 = refVertices[(referenceEdge + 1) % refVertices.Length];

        // Incident edge: the one whose normal is most opposed to the reference normal.
        var incVertices = incident.WorldVertices;
        int incidentEdge = 0;
        float minDot = float.MaxValue;
        for (int i = 0; i < incVertices.Length; i++)
        {
            float d = Vector2Utils.Dot(incident.WorldNormals[i], refNormal);
            if (d < minDot)
            {
                minDot = d;
                incidentEdge = i;
            }
        }

        var i1 = incVertices[incidentEdge];
        var i2 = incVertices[(incidentEdge + 1) % incVertices.Length];

        // Clip the incident edge to the side planes of the reference edge.
        var tangent = Vector2Utils.Normalize(r2 - r1);
        if (!ClipSegment(ref i1, ref i2, tangent, Vector2Utils.Dot(tangent, r1))) return;
        if (!ClipSegment(ref i1, ref i2, -tangent, -Vector2Utils.Dot(tangent, r2))) return;

        // Normal from A to B.
        var normal = referenceIsA ? refNormal : -refNormal;
        float faceOffset = Vector2Utils.Dot(refNormal, r1);

        var contacts = new List<Vector2f>(2);
        float maxDepth = 0;
        foreach (var p in new[] { i1, i2 })
        {
            float depth = faceOffset - Vector2Utils.Dot(refNormal, p);
            if (depth <= 0) continue;
            contacts.Add(p);
            maxDepth = MathF.Max(maxDepth, depth);
        }

        if (contacts.Count == 0) return;

        // Separate once with the deepest point (doing it per point would push twice as far on flat contacts),
        // then apply the impulse at every contact point.
        solver.Separate(ContactSide.Rigid(a, contacts[0]), ContactSide.Rigid(b, contacts[0]), normal, maxDepth);
        var sidesA = contacts.Select(p => ContactSide.Rigid(a, p)).ToArray();
        var sidesB = contacts.Select(p => ContactSide.Rigid(b, p)).ToArray();
        solver.ApplyManifoldImpulse(sidesA, sidesB, normal);
    }

    /// <summary>Largest signed distance from an edge of <paramref name="a"/> to the deepest vertex of
    /// <paramref name="b"/>. Positive means a separating axis exists (no collision).</summary>
    private static float MaxSeparation(RigidBody a, RigidBody b, out int bestEdge)
    {
        bestEdge = 0;
        float best = float.MinValue;
        for (int i = 0; i < a.WorldVertices.Length; i++)
        {
            var normal = a.WorldNormals[i];
            var onEdge = a.WorldVertices[i];
            float minProjection = float.MaxValue;
            foreach (var v in b.WorldVertices)
                minProjection = MathF.Min(minProjection, Vector2Utils.Dot(normal, v - onEdge));
            if (minProjection > best)
            {
                best = minProjection;
                bestEdge = i;
            }
        }

        return best;
    }

    /// <summary>Keeps the part of segment v1-v2 where dot(direction, p) >= min.</summary>
    private static bool ClipSegment(ref Vector2f v1, ref Vector2f v2, Vector2f direction, float min)
    {
        float d1 = Vector2Utils.Dot(direction, v1) - min;
        float d2 = Vector2Utils.Dot(direction, v2) - min;
        if (d1 < 0 && d2 < 0) return false;
        if (d1 < 0) v1 += (v2 - v1) * (d1 / (d1 - d2));
        else if (d2 < 0) v2 += (v1 - v2) * (d2 / (d2 - d1));
        return true;
    }
}
