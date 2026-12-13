using SFML.Graphics;
using SFML.System;
using SoftyEngine.Core;
using SoftyEngine.Physics.Bodies;
using SoftyEngine.Physics.Joints;
using Transform = SoftyEngine.Core.Transform;

namespace SoftyEngine.Rendering;

/// <summary>Draws shape renderers (in creation order), soft bodies and, optionally, joints.</summary>
public sealed class RenderSystem : SceneSystem
{
    private static readonly Color JointColor = new(230, 230, 230);
    private static readonly Color PinColor = new(255, 200, 60);
    private const float RadiansToDegrees = 180f / MathF.PI;

    private readonly VertexArray _line = new(PrimitiveType.Lines, 2);
    private readonly CircleShape _jointDot = new(4f) { Origin = new Vector2f(4f, 4f) };

    public bool DrawJoints { get; set; } = true;

    public override void Render(RenderTarget target)
    {
        DrawShapes(target);
        DrawSoftBodies(target);
        if (DrawJoints) DrawDistanceJoints(target);
    }

    private void DrawShapes(RenderTarget target)
    {
        foreach (var renderer in Scene.GetComponents<ShapeRenderer>())
        {
            var transform = renderer.Entity.GetRequired<Transform>();
            var shape = renderer.Shape;
            shape.Position = transform.GlobalPosition;
            shape.Rotation = transform.GlobalRotation * RadiansToDegrees; // SFML uses degrees
            shape.Scale = transform.GlobalScale;
            target.Draw(shape);
        }
    }

    private void DrawSoftBodies(RenderTarget target)
    {
        foreach (var renderer in Scene.GetComponents<SoftBodyRenderer>())
        {
            var springs = renderer.Entity.GetRequired<SoftBody>().Springs;
            for (int i = 0; i < springs.Count; i++)
            {
                var color = renderer.SpringColor(i);
                DrawLine(target, springs[i].A.Position, springs[i].B.Position, color, color);
            }
        }
    }

    private void DrawDistanceJoints(RenderTarget target)
    {
        foreach (var joint in Scene.GetComponents<DistanceJoint>())
        {
            var a = joint.AnchorA.WorldPosition;
            var b = joint.AnchorB.WorldPosition;
            DrawLine(target, a, b, JointColor, JointColor);
            DrawDot(target, a, joint.AnchorA.IsWorld ? PinColor : JointColor);
            DrawDot(target, b, joint.AnchorB.IsWorld ? PinColor : JointColor);
        }
    }

    public void DrawLine(RenderTarget target, Vector2f from, Vector2f to, Color fromColor, Color toColor)
    {
        _line[0] = new Vertex(from, fromColor);
        _line[1] = new Vertex(to, toColor);
        target.Draw(_line);
    }

    private void DrawDot(RenderTarget target, Vector2f position, Color color)
    {
        _jointDot.Position = position;
        _jointDot.FillColor = color;
        target.Draw(_jointDot);
    }
}
