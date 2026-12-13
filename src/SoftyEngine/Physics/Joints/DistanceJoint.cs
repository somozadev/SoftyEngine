using SoftyEngine.Core;
using SoftyEngine.Maths;

namespace SoftyEngine.Physics.Joints;

/// <summary>
/// Keeps two anchors at a fixed distance, like a rod. Unlike a soft-body <see cref="Bodies.Spring"/> (a force that
/// lets the length stretch) it is solved as a constraint, so it does not oscillate, and it applies torque to rigid
/// bodies anchored away from their centre. Lives on the entity of one of the bodies it connects
/// (see <see cref="Connect"/>) and is removed when either body is destroyed.
/// </summary>
public sealed class DistanceJoint : Component
{
    public DistanceJoint(JointAnchor anchorA, JointAnchor anchorB, float? restLength = null, float stiffness = 1f)
    {
        AnchorA = anchorA;
        AnchorB = anchorB;
        RestLength = restLength ?? Vector2Utils.Distance(anchorA.WorldPosition, anchorB.WorldPosition);
        Stiffness = stiffness;
    }

    public JointAnchor AnchorA { get; }
    public JointAnchor AnchorB { get; }
    public float RestLength { get; set; }

    /// <summary>Fraction of the error corrected per iteration: 1 = rigid rod, lower values = softer link.</summary>
    public float Stiffness
    {
        get => _stiffness;
        set => _stiffness = Math.Clamp(value, 0f, 1f);
    }

    /// <summary>
    /// Whether the two connected bodies still collide with each other. Off by default (as in Box2D): otherwise
    /// a rod shorter than the bodies' size makes the joint and the collision fight forever.
    /// </summary>
    public bool CollideConnected { get; set; }

    public bool IsBroken => AnchorA.IsBroken || AnchorB.IsBroken;

    public float Length => Vector2Utils.Distance(AnchorA.WorldPosition, AnchorB.WorldPosition);

    private float _stiffness;

    /// <summary>Creates a joint and attaches it to the entity of one of the bodies it connects.</summary>
    public static DistanceJoint Connect(JointAnchor a, JointAnchor b)
    {
        var owner = a.Body?.Entity ?? b.Body?.Entity ??
                    throw new ArgumentException("At least one anchor must be on a body.");
        return owner.Add(new DistanceJoint(a, b));
    }

    /// <summary>One Gauss-Seidel step: fix the length (positions and angles), then remove the stretching velocity.</summary>
    internal void Solve()
    {
        var pa = AnchorA.WorldPosition;
        var pb = AnchorB.WorldPosition;
        var delta = pb - pa;
        float length = Vector2Utils.Magnitude(delta);
        if (length < 1e-5f) return;
        var normal = delta / length;

        var sideA = AnchorA.ToSide(pa);
        var sideB = AnchorB.ToSide(pb);
        float k = sideA.InvMassAlong(normal) + sideB.InvMassAlong(normal);
        if (k <= 0) return;

        // Position: stretched (error > 0) pulls the ends together, compressed pushes them apart.
        float error = length - RestLength;
        float lambda = -error * Stiffness / k;
        sideA.ApplyPositionImpulse(-normal * lambda);
        sideB.ApplyPositionImpulse(normal * lambda);

        // Velocity: a rod transmits no relative speed along its axis.
        float normalSpeed = Vector2Utils.Dot(sideB.Velocity - sideA.Velocity, normal);
        float j = -normalSpeed * Stiffness / k;
        sideA.ApplyImpulse(-normal * j);
        sideB.ApplyImpulse(normal * j);
    }
}
