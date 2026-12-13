using SFML.System;
using SoftyEngine.Maths;
using SoftyEngine.Physics.Bodies;

namespace SoftyEngine.Physics.Collision;

/// <summary>Geometric queries shared by the narrowphase colliders.</summary>
internal static class ContactGeometry
{
    public const float Epsilon = 1e-4f;

    /// <summary>Even-odd ray casting test (works for the concave outlines a deformed soft body can have).</summary>
    public static bool PointInPolygon(Vector2f p, IReadOnlyList<PointMass> polygon)
    {
        bool inside = false;
        for (int i = 0, j = polygon.Count - 1; i < polygon.Count; j = i++)
        {
            var a = polygon[i].Position;
            var b = polygon[j].Position;
            if ((a.Y > p.Y) != (b.Y > p.Y) && p.X < (b.X - a.X) * (p.Y - a.Y) / (b.Y - a.Y) + a.X)
                inside = !inside;
        }

        return inside;
    }

    public static Vector2f ClosestPointOnSegment(Vector2f point, Vector2f start, Vector2f end, out float t)
    {
        var segment = end - start;
        float lengthSq = Vector2Utils.SqrMagnitude(segment);
        if (lengthSq < 1e-12f)
        {
            t = 0;
            return start;
        }

        t = Math.Clamp(Vector2Utils.Dot(point - start, segment) / lengthSq, 0f, 1f);
        return start + segment * t;
    }

    /// <summary>The edge of <paramref name="hull"/> closest to <paramref name="point"/>.</summary>
    public static bool ClosestEdge(IReadOnlyList<PointMass> hull, Vector2f point, out int edge, out float t,
        out Vector2f closest, out float distance)
    {
        edge = -1;
        t = 0;
        closest = default;
        float bestDistSq = float.MaxValue;
        for (int i = 0; i < hull.Count; i++)
        {
            var candidate = ClosestPointOnSegment(point, hull[i].Position, hull[(i + 1) % hull.Count].Position,
                out float candidateT);
            float distSq = Vector2Utils.SqrMagnitude(candidate - point);
            if (distSq < bestDistSq)
            {
                bestDistSq = distSq;
                edge = i;
                t = candidateT;
                closest = candidate;
            }
        }

        distance = MathF.Sqrt(bestDistSq);
        return edge >= 0 && distance > Epsilon;
    }

    /// <summary>
    /// Edge a point inside <paramref name="hull"/> should be pushed out through: the edge it crossed during the
    /// last step (traced back with its relative velocity), or else the closest edge.
    /// The closest edge alone fails when bodies are perfectly aligned (e.g. two boxes spawned at the same x):
    /// the vertex then lies exactly on a side edge at distance 0, nothing gets resolved and they pass through.
    /// </summary>
    public static bool EntryEdge(IReadOnlyList<PointMass> hull, Vector2f point, Vector2f relativeVelocity, float dt,
        out int edge, out float t, out Vector2f closest, out float distance)
    {
        var previous = point - relativeVelocity * dt;
        float firstCrossing = float.MaxValue;
        int crossedEdge = -1;
        for (int i = 0; i < hull.Count; i++)
        {
            if (SegmentIntersection(previous, point, hull[i].Position, hull[(i + 1) % hull.Count].Position,
                    out float along) && along < firstCrossing)
            {
                firstCrossing = along;
                crossedEdge = i;
            }
        }

        if (crossedEdge >= 0)
        {
            edge = crossedEdge;
            closest = ClosestPointOnSegment(point, hull[edge].Position, hull[(edge + 1) % hull.Count].Position, out t);
            distance = Vector2Utils.Distance(closest, point);
            if (distance > Epsilon) return true;
        }

        return ClosestEdge(hull, point, out edge, out t, out closest, out distance);
    }

    /// <summary>If <paramref name="point"/> is inside the convex polygon, returns the outward normal of the
    /// closest face and how deep the point is behind it. Needs up-to-date world geometry.</summary>
    public static bool PenetrationIntoPolygon(RigidBody polygon, Vector2f point, out Vector2f normal, out float depth)
    {
        normal = default;
        depth = float.MaxValue;
        var vertices = polygon.WorldVertices;
        for (int i = 0; i < vertices.Length; i++)
        {
            float d = Vector2Utils.Dot(polygon.WorldNormals[i], vertices[i] - point);
            if (d <= 0) return false; // outside this face, so outside the convex polygon
            if (d < depth)
            {
                depth = d;
                normal = polygon.WorldNormals[i];
            }
        }

        return true;
    }

    /// <summary>Do segments p1-p2 and q1-q2 cross? <paramref name="along"/> is the position on p1-p2 (0..1).</summary>
    private static bool SegmentIntersection(Vector2f p1, Vector2f p2, Vector2f q1, Vector2f q2, out float along)
    {
        along = 0;
        var r = p2 - p1;
        var s = q2 - q1;
        float denominator = Vector2Utils.Cross(r, s);
        if (MathF.Abs(denominator) < 1e-9f) return false; // parallel
        var diff = q1 - p1;
        along = Vector2Utils.Cross(diff, s) / denominator;
        float onEdge = Vector2Utils.Cross(diff, r) / denominator;
        return along >= 0 && along <= 1 && onEdge >= 0 && onEdge <= 1;
    }
}
