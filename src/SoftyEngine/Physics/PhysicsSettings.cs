using SFML.System;

namespace SoftyEngine.Physics;

/// <summary>
/// Tunable simulation parameters of one <see cref="PhysicsWorld"/>. Plain fields so they can be edited live
/// (e.g. bound to UI sliders by reference).
/// </summary>
public sealed class PhysicsSettings
{
    public Vector2f Gravity = new(0, 600f);

    /// <summary>Bodies are kept inside the rectangle (0, 0) - WorldSize.</summary>
    public Vector2f WorldSize = new(1920, 1080);

    // Contacts
    public float Restitution = 0.3f;
    public float Friction = 0.4f;
    public int CollisionIterations = 4;

    // Joints
    public int JointIterations = 8;
}
