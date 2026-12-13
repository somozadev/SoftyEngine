using SFML.System;

namespace SoftyEngine.Physics.Bodies;

/// <summary>A vertex of a <see cref="SoftBody"/>: a particle with mass, moved by springs and collisions.</summary>
public sealed class PointMass
{
    internal PointMass(SoftBody owner, float mass, Vector2f position)
    {
        Owner = owner;
        Mass = mass;
        Position = position;
    }

    public SoftBody Owner { get; }
    public float Mass { get; set; }
    public Vector2f Position { get; set; }
    public Vector2f Velocity { get; set; }

    /// <summary>Accumulated this step by the integrator (forces / mass + gravity), then reset.</summary>
    internal Vector2f Acceleration { get; set; }

    internal void AddForce(Vector2f force) => Acceleration += force / Mass;
}
