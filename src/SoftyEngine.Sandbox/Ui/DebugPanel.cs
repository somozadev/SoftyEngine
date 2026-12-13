using ImGuiNET;
using SFML.System;
using SoftyEngine.Physics;
using SoftyEngine.Physics.Bodies;
using NVector2 = System.Numerics.Vector2;
using NVector4 = System.Numerics.Vector4;

namespace SoftyEngine.Sandbox.Ui;

/// <summary>Debug panel (H toggles it): spawn options and live physics parameters.</summary>
internal sealed class DebugPanel(SandboxState state, PhysicsWorld physics, JointTool joints, Action resetScene)
{
    private static readonly string[] ShapeNames = ["Circle", "Square", "Triangle", "Polygon"];
    private static readonly NVector4 Highlight = new(1, 0.8f, 0.25f, 1);

    public void Draw()
    {
        ImGui.SetNextWindowPos(new NVector2(physics.Settings.WorldSize.X - 340, 10), ImGuiCond.FirstUseEver);
        ImGui.SetNextWindowSize(new NVector2(330, 0), ImGuiCond.FirstUseEver);
        if (ImGui.Begin("SoftyEngine  (H to hide)"))
        {
            DrawStats();
            DrawSpawn();
            DrawSimulation();
            DrawSoftBodies();
            DrawMousePush();
            DrawJoints();
        }

        ImGui.End();
    }

    private void DrawStats()
    {
        var bodies = physics.Bodies;
        int softCount = bodies.Count(b => b is SoftBody);
        ImGui.Text($"FPS {state.Fps:F0}   bodies {bodies.Count} ({softCount} soft, {bodies.Count - softCount} rigid)");
        ImGui.Text($"joints {physics.Joints.Count}");
    }

    private void DrawSpawn()
    {
        if (!ImGui.CollapsingHeader("Spawn (right click)", ImGuiTreeNodeFlags.DefaultOpen)) return;

        int mode = state.SpawnRigid ? 1 : 0;
        ImGui.RadioButton("Soft body", ref mode, 0);
        ImGui.SameLine();
        ImGui.RadioButton("Rigid body", ref mode, 1);
        state.SpawnRigid = mode == 1;

        int shape = (int)state.SelectedShape;
        if (ImGui.Combo("Shape", ref shape, ShapeNames, ShapeNames.Length))
            state.SelectedShape = (BodyShape)shape;
    }

    private void DrawSimulation()
    {
        if (!ImGui.CollapsingHeader("Simulation", ImGuiTreeNodeFlags.DefaultOpen)) return;

        var settings = physics.Settings;
        ImGui.Checkbox("Paused (P)", ref state.Paused);
        ImGui.SameLine();
        ImGui.BeginDisabled(!state.Paused);
        if (ImGui.Button("Step (N)")) state.StepRequested = true;
        ImGui.EndDisabled();
        ImGui.SameLine();
        if (ImGui.Button("Reset (R)")) resetScene();

        var gravity = new NVector2(settings.Gravity.X, settings.Gravity.Y);
        if (ImGui.SliderFloat2("Gravity", ref gravity, -1500, 1500, "%.0f"))
            settings.Gravity = new Vector2f(gravity.X, gravity.Y);
        ImGui.SliderFloat("Restitution", ref settings.Restitution, 0, 1);
        ImGui.SliderFloat("Friction", ref settings.Friction, 0, 1.5f);
        ImGui.SliderInt("Collision iterations", ref settings.CollisionIterations, 1, 16);
    }

    private void DrawSoftBodies()
    {
        if (!ImGui.CollapsingHeader("Soft bodies")) return;

        bool changed = ImGui.SliderFloat("Shape stiffness", ref state.SoftShapeStiffness, 0, 300, "%.0f");
        changed |= ImGui.SliderFloat("Shape damping", ref state.SoftShapeDamping, 0, 10);
        ImGui.TextDisabled("0 = springs only");
        if (!changed) return;

        foreach (var soft in physics.Bodies.OfType<SoftBody>())
        {
            soft.ShapeStiffness = state.SoftShapeStiffness;
            soft.ShapeDamping = state.SoftShapeDamping;
        }
    }

    private void DrawMousePush()
    {
        if (!ImGui.CollapsingHeader("Mouse push (left click)")) return;

        ImGui.SliderFloat("Strength", ref state.PushStrengthPerSecond, 0, 40000, "%.0f");
        ImGui.SliderFloat("Radius", ref state.PushRadius, 10, 400, "%.0f");
    }

    private void DrawJoints()
    {
        if (!ImGui.CollapsingHeader("Joints (J)", ImGuiTreeNodeFlags.DefaultOpen)) return;

        ImGui.TextWrapped("J over a body (or empty space to pin to the world) picks the first end, " +
                          "J again the second. Esc cancels.");
        if (joints.Pending != null)
            ImGui.TextColored(Highlight, "Waiting for the second end...");
        ImGui.SliderInt("Joint iterations", ref physics.Settings.JointIterations, 1, 30);
        if (ImGui.Button("Remove all joints")) joints.RemoveAll();
    }
}
