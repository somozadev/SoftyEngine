using SFML.Graphics;
using SFML.System;
using SoftyEngine.Physics.Bodies;

namespace SoftyEngine.Rendering;

/// <summary>Builds SFML shapes that match a <see cref="RigidBody"/>'s geometry (origin at its centre of mass).</summary>
public static class RigidBodyShapes
{
    public static Shape Outline(RigidBody body, Color outline, Color fill, float thickness = 1f)
    {
        Shape shape;
        if (body.IsCircle)
        {
            shape = new CircleShape(body.Radius) { Origin = new Vector2f(body.Radius, body.Radius) };
        }
        else
        {
            var polygon = new ConvexShape((uint)body.LocalVertices.Count);
            for (int i = 0; i < body.LocalVertices.Count; i++)
                polygon.SetPoint((uint)i, body.LocalVertices[i]);
            shape = polygon;
        }

        shape.OutlineColor = outline;
        shape.OutlineThickness = thickness;
        shape.FillColor = fill;
        return shape;
    }

    /// <summary>A line from the centre to the edge, so a spinning circle is visibly rotating.</summary>
    public static Shape RotationMarker(RigidBody body, Color color, float thickness = 1.5f) =>
        new RectangleShape(new Vector2f(body.Radius, thickness))
        {
            Origin = new Vector2f(0, thickness / 2),
            FillColor = color
        };
}
