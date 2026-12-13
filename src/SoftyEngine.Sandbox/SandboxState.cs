using SoftyEngine.Physics.Bodies;

namespace SoftyEngine.Sandbox;

/// <summary>What the user has chosen in the sandbox: spawn options, pause, mouse push. Edited by keys and the debug panel.</summary>
internal sealed class SandboxState
{
    public bool SpawnRigid;
    public BodyShape RigidShape = BodyShape.Circle;
    public BodyShape SoftShape = BodyShape.Circle;

    public bool Paused;
    public bool StepRequested;
    public bool ShowPanel = true;

    /// <summary>Mouse push (left click): velocity change per second at the cursor, and its reach.</summary>
    public float PushStrengthPerSecond = 9000f;
    public float PushRadius = 100f;

    /// <summary>Applied to new soft bodies (the panel also updates the existing ones).</summary>
    public float SoftShapeStiffness = SoftBody.DefaultShapeStiffness;
    public float SoftShapeDamping = SoftBody.DefaultShapeDamping;

    public float Fps;

    public BodyShape SelectedShape
    {
        get => SpawnRigid ? RigidShape : SoftShape;
        set
        {
            if (SpawnRigid) RigidShape = value;
            else SoftShape = value;
        }
    }

    /// <summary>Seconds between spawns while the right button is held.</summary>
    public float SpawnCooldown => SpawnRigid ? 0.05f : 0.6f;

    public void CycleShape() => SelectedShape = (BodyShape)(((int)SelectedShape + 1) % Enum.GetValues<BodyShape>().Length);
}
