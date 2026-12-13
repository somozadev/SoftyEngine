using SFML.System;
using SoftyEngine.Maths;
using SoftyEngine.Physics.Bodies;

namespace SoftyEngine.Physics.Collision;

/// <summary>
/// One side of a contact or joint. It can be a rigid body (linear + angular response at an arm <c>r</c> from its
/// centre of mass), a single soft-body vertex, a point on a soft-body edge (shared between the edge's two
/// vertices with weights 1-t and t), or static (the world border or a world pin: infinite mass).
/// </summary>
internal readonly struct ContactSide
{
    private readonly RigidBody? _rigid;
    private readonly Vector2f _arm;
    private readonly PointMass? _p1, _p2;
    private readonly float _w1, _w2;

    private ContactSide(RigidBody? rigid, Vector2f arm, PointMass? p1, float w1, PointMass? p2, float w2)
    {
        _rigid = rigid;
        _arm = arm;
        _p1 = p1;
        _w1 = w1;
        _p2 = p2;
        _w2 = w2;
    }

    public static ContactSide Static => default;

    public static ContactSide Rigid(RigidBody body, Vector2f contactPoint) =>
        new(body, contactPoint - body.Position, null, 0, null, 0);

    public static ContactSide Vertex(PointMass point) => new(null, default, point, 1, null, 0);

    public static ContactSide Edge(PointMass a, PointMass b, float t) => new(null, default, a, 1 - t, b, t);

    /// <summary>The point at parameter <paramref name="t"/> of edge <paramref name="edge"/> of an outline.</summary>
    public static ContactSide Edge(IReadOnlyList<PointMass> hull, int edge, float t) =>
        Edge(hull[edge], hull[(edge + 1) % hull.Count], t);

    /// <summary>Inverse mass for a translation of the contact point (no rotation).</summary>
    public float LinearInvMass
    {
        get
        {
            if (_rigid != null) return 1 / _rigid.Mass;
            float inv = 0;
            if (_p1 != null) inv += _w1 * _w1 / _p1.Mass;
            if (_p2 != null) inv += _w2 * _w2 / _p2.Mass;
            return inv;
        }
    }

    /// <summary>Inverse effective mass for an impulse along <paramref name="direction"/> (includes rotation).</summary>
    public float InvMassAlong(Vector2f direction)
    {
        if (_rigid == null) return LinearInvMass;
        float rn = Vector2Utils.Cross(_arm, direction);
        return 1 / _rigid.Mass + rn * rn / _rigid.Inertia;
    }

    /// <summary>Velocity of the material at the contact point.</summary>
    public Vector2f Velocity
    {
        get
        {
            if (_rigid != null)
                return _rigid.Velocity + new Vector2f(-_rigid.AngularVelocity * _arm.Y, _rigid.AngularVelocity * _arm.X);
            var v = new Vector2f(0, 0);
            if (_p1 != null) v += _p1.Velocity * _w1;
            if (_p2 != null) v += _p2.Velocity * _w2;
            return v;
        }
    }

    public void ApplyImpulse(Vector2f impulse)
    {
        if (_rigid != null)
        {
            _rigid.Velocity += impulse / _rigid.Mass;
            _rigid.AngularVelocity += Vector2Utils.Cross(_arm, impulse) / _rigid.Inertia;
            return;
        }

        if (_p1 != null) _p1.Velocity += impulse * (_w1 / _p1.Mass);
        if (_p2 != null) _p2.Velocity += impulse * (_w2 / _p2.Mass);
    }

    /// <summary>
    /// Position-level impulse: like <see cref="ApplyImpulse"/> but it changes position (and, for rigid bodies,
    /// the angle) instead of velocity. Used by joints, which must be able to rotate the bodies they hold.
    /// </summary>
    public void ApplyPositionImpulse(Vector2f impulse)
    {
        if (_rigid != null)
        {
            _rigid.Position += impulse / _rigid.Mass;
            _rigid.Angle += Vector2Utils.Cross(_arm, impulse) / _rigid.Inertia;
            return;
        }

        if (_p1 != null) _p1.Position += impulse * (_w1 / _p1.Mass);
        if (_p2 != null) _p2.Position += impulse * (_w2 / _p2.Mass);
    }

    /// <summary>Moves the contact point by <paramref name="delta"/> (rigid bodies only translate).</summary>
    public void Move(Vector2f delta)
    {
        if (_rigid != null)
        {
            _rigid.Position += delta;
            return;
        }

        float inv = LinearInvMass;
        if (inv <= 0) return;
        if (_p1 != null) _p1.Position += delta * (_w1 / _p1.Mass / inv);
        if (_p2 != null) _p2.Position += delta * (_w2 / _p2.Mass / inv);
    }
}
