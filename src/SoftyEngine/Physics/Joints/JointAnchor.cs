using SFML.System;
using SoftyEngine.Maths;
using SoftyEngine.Physics.Bodies;
using SoftyEngine.Physics.Collision;

namespace SoftyEngine.Physics.Joints;

/// <summary>
/// One end of a <see cref="DistanceJoint"/>: a point on a rigid body (it moves and rotates with it), a single
/// soft-body vertex, or a fixed point in the world.
/// </summary>
public readonly struct JointAnchor
{
    private JointAnchor(RigidBody? rigid, PointMass? point, Vector2f offset)
    {
        Rigid = rigid;
        Point = point;
        Offset = offset;
    }

    public RigidBody? Rigid { get; }
    public PointMass? Point { get; }

    /// <summary>For rigid anchors: offset from the centre of mass in body space. For world anchors: the position.</summary>
    public Vector2f Offset { get; }

    /// <summary>Anchor at <paramref name="worldPoint"/> on a rigid body (remembered in body space).</summary>
    public static JointAnchor OnRigid(RigidBody body, Vector2f worldPoint) =>
        new(body, null, Vector2Utils.Rotate(worldPoint - body.Position, -body.Angle));

    public static JointAnchor OnPoint(PointMass point) => new(null, point, default);

    public static JointAnchor World(Vector2f position) => new(null, null, position);

    /// <summary>The anchor under <paramref name="position"/>: a point on that body (the nearest vertex for soft
    /// bodies), or a world pin when <paramref name="body"/> is null.</summary>
    public static JointAnchor At(PhysicsBody? body, Vector2f position) => body switch
    {
        RigidBody rigid => OnRigid(rigid, position),
        SoftBody soft => OnPoint(soft.NearestPoint(position)),
        _ => World(position)
    };

    public bool IsWorld => Rigid == null && Point == null;

    /// <summary>The body this end belongs to; null for world anchors.</summary>
    public PhysicsBody? Body => (PhysicsBody?)Rigid ?? Point?.Owner;

    /// <summary>The body this end belongs to has been destroyed.</summary>
    public bool IsBroken => Body?.IsDestroyed ?? false;

    public Vector2f WorldPosition
    {
        get
        {
            if (Rigid != null) return Rigid.Position + Vector2Utils.Rotate(Offset, Rigid.Angle);
            if (Point != null) return Point.Position;
            return Offset;
        }
    }

    internal ContactSide ToSide(Vector2f worldPosition)
    {
        if (Rigid != null) return ContactSide.Rigid(Rigid, worldPosition);
        if (Point != null) return ContactSide.Vertex(Point);
        return ContactSide.Static;
    }
}
