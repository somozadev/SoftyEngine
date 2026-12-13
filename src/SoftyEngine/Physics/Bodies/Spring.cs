namespace SoftyEngine.Physics.Bodies;

/// <summary>Damped elastic link between two vertices of a soft body (a force, so it can stretch).</summary>
public sealed class Spring
{
    internal Spring(PointMass a, PointMass b, float restLength, float stiffness, float damping)
    {
        A = a;
        B = b;
        RestLength = restLength;
        Stiffness = stiffness;
        Damping = damping;
    }

    public PointMass A { get; }
    public PointMass B { get; }
    public float RestLength { get; }
    public float Stiffness { get; set; }
    public float Damping { get; set; }
}
