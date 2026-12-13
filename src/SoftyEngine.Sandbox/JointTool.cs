using SFML.System;
using SoftyEngine.Physics;
using SoftyEngine.Physics.Joints;

namespace SoftyEngine.Sandbox;

/// <summary>
/// Creates joints with two presses of J: the first picks an end under the mouse (a point on a rigid body, the
/// nearest vertex of a soft body, or a world pin on empty space), the second creates the joint.
/// </summary>
internal sealed class JointTool(PhysicsWorld physics)
{
    /// <summary>First end of the joint being created, or null.</summary>
    public JointAnchor? Pending { get; private set; }

    public void Pick(Vector2f mouse)
    {
        var anchor = JointAnchor.At(physics.FindBodyAt(mouse), mouse);
        if (Pending is not { } first)
        {
            Pending = anchor;
            return;
        }

        Pending = null;
        if (first.IsWorld && anchor.IsWorld) return; // a rod between two fixed points does nothing
        if (SameEnd(first, anchor)) return;
        DistanceJoint.Connect(first, anchor);
    }

    public void Cancel() => Pending = null;

    public void RemoveAll()
    {
        foreach (var joint in physics.Joints.ToList())
            joint.Entity.Remove(joint);
    }

    private static bool SameEnd(JointAnchor a, JointAnchor b) =>
        (a.Rigid != null && a.Rigid == b.Rigid) || (a.Point != null && a.Point == b.Point);
}
