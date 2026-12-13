using SFML.System;
using SoftyEngine.Maths;

namespace SoftyEngine.Physics.Collision;

/// <summary>Turns a contact (two sides, a normal from A to B and a depth) into position and velocity changes.</summary>
internal sealed class ContactSolver(PhysicsSettings settings)
{
    /// <summary>Below this approach speed contacts don't bounce, so resting bodies don't jitter.</summary>
    private const float RestingSpeed = 40f;

    private const int ManifoldIterations = 8;

    /// <summary>Separates and then applies the impulse. B separates along +normal, A along -normal.</summary>
    public void Resolve(ContactSide a, ContactSide b, Vector2f normal, float depth)
    {
        Separate(a, b, normal, depth);
        ApplyImpulse(a, b, normal);
    }

    /// <summary>Positional correction, split between both sides by inverse mass.</summary>
    public void Separate(ContactSide a, ContactSide b, Vector2f normal, float depth)
    {
        if (depth <= 0) return;
        float invA = a.LinearInvMass, invB = b.LinearInvMass;
        float inv = invA + invB;
        if (inv <= 0) return;
        a.Move(-normal * (depth * invA / inv));
        b.Move(normal * (depth * invB / inv));
    }

    /// <summary>Normal impulse (restitution) plus Coulomb friction, both with angular response for rigid sides.</summary>
    public void ApplyImpulse(ContactSide a, ContactSide b, Vector2f normal)
    {
        Vector2f relative = b.Velocity - a.Velocity;
        float normalSpeed = Vector2Utils.Dot(relative, normal);
        if (normalSpeed >= 0) return; // already separating

        float k = a.InvMassAlong(normal) + b.InvMassAlong(normal);
        if (k <= 0) return;
        float restitution = -normalSpeed > RestingSpeed ? settings.Restitution : 0;
        float jn = -(1 + restitution) * normalSpeed / k;
        a.ApplyImpulse(-normal * jn);
        b.ApplyImpulse(normal * jn);

        relative = b.Velocity - a.Velocity;
        Vector2f tangent = relative - normal * Vector2Utils.Dot(relative, normal);
        float tangentSpeed = Vector2Utils.Magnitude(tangent);
        if (tangentSpeed < 1e-4f) return;
        tangent /= tangentSpeed;

        float kt = a.InvMassAlong(tangent) + b.InvMassAlong(tangent);
        if (kt <= 0) return;
        float jt = MathF.Min(tangentSpeed / kt, settings.Friction * jn);
        a.ApplyImpulse(tangent * jt);
        b.ApplyImpulse(-tangent * jt);
    }

    /// <summary>
    /// Impulses for a contact with several points (a box lying on the floor or on another box), solved together
    /// with accumulated, clamped impulses (as in Box2D). Applying them one point at a time over-corrects the
    /// first point and a resting box rocks forever, because an impulse already applied can never be taken back.
    /// </summary>
    public void ApplyManifoldImpulse(ReadOnlySpan<ContactSide> sideA, ReadOnlySpan<ContactSide> sideB, Vector2f normal)
    {
        int count = sideA.Length;
        Span<float> normalImpulse = stackalloc float[count];
        Span<float> frictionImpulse = stackalloc float[count];
        Span<float> targetSpeed = stackalloc float[count];
        var tangent = new Vector2f(-normal.Y, normal.X);

        for (int i = 0; i < count; i++)
        {
            float approach = Vector2Utils.Dot(sideB[i].Velocity - sideA[i].Velocity, normal);
            // Bounce only on real impacts; resting contacts just stop (no jitter).
            targetSpeed[i] = -approach > RestingSpeed ? -settings.Restitution * approach : 0;
        }

        for (int iteration = 0; iteration < ManifoldIterations; iteration++)
        {
            for (int i = 0; i < count; i++)
            {
                var a = sideA[i];
                var b = sideB[i];

                float k = a.InvMassAlong(normal) + b.InvMassAlong(normal);
                if (k <= 0) continue;
                float normalSpeed = Vector2Utils.Dot(b.Velocity - a.Velocity, normal);
                float total = MathF.Max(normalImpulse[i] + (targetSpeed[i] - normalSpeed) / k, 0);
                float delta = total - normalImpulse[i];
                normalImpulse[i] = total;
                a.ApplyImpulse(-normal * delta);
                b.ApplyImpulse(normal * delta);

                float kt = a.InvMassAlong(tangent) + b.InvMassAlong(tangent);
                if (kt <= 0) continue;
                float tangentSpeed = Vector2Utils.Dot(b.Velocity - a.Velocity, tangent);
                float maxFriction = settings.Friction * normalImpulse[i];
                float totalFriction = Math.Clamp(frictionImpulse[i] - tangentSpeed / kt, -maxFriction, maxFriction);
                float frictionDelta = totalFriction - frictionImpulse[i];
                frictionImpulse[i] = totalFriction;
                a.ApplyImpulse(-tangent * frictionDelta);
                b.ApplyImpulse(tangent * frictionDelta);
            }
        }
    }
}
