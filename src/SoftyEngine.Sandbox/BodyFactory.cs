using SFML.Graphics;
using SFML.System;
using SoftyEngine.Core;
using SoftyEngine.Physics.Bodies;
using SoftyEngine.Rendering;
using Transform = SoftyEngine.Core.Transform;

namespace SoftyEngine.Sandbox;

/// <summary>Spawns the sandbox's bodies: an entity with transform, body and renderers, with random colours.</summary>
internal sealed class BodyFactory(Scene scene, SandboxState state)
{
    public static readonly Color Background = new(25, 25, 24);

    private const float SoftBodySize = 100f;
    private const float RigidMinSize = 60.05f;
    private const float RigidMaxSize = 60.5f;

    private readonly Random _random = new();

    public SoftBody SpawnSoftBody(Vector2f position, BodyShape shape)
    {
        var entity = scene.CreateEntity($"Soft {shape}");
        entity.Add(new Transform(position));
        var body = entity.Add(new SoftBody(shape, SoftBodySize)
        {
            ShapeStiffness = state.SoftShapeStiffness,
            ShapeDamping = state.SoftShapeDamping
        });
        entity.Add(new SoftBodyRenderer(body.Springs.Select(_ => RandomColor())));
        return body;
    }

    public RigidBody SpawnRigidBody(Vector2f position, BodyShape shape)
    {
        var entity = scene.CreateEntity($"Rigid {shape}");
        entity.Add(new Transform(position));
        float size = RigidMinSize + _random.NextSingle() * (RigidMaxSize - RigidMinSize);
        var body = entity.Add(new RigidBody(shape, size));

        var color = RandomColor();
        entity.Add(new ShapeRenderer(RigidBodyShapes.Outline(body, color, Background)));
        if (body.IsCircle)
            entity.Add(new ShapeRenderer(RigidBodyShapes.RotationMarker(body, color)));
        return body;
    }

    private Color RandomColor() => new((byte)_random.Next(256), (byte)_random.Next(256), (byte)_random.Next(256));
}
