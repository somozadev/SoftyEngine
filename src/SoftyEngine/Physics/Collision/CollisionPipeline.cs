using SoftyEngine.Core;
using SoftyEngine.Physics.Bodies;
using SoftyEngine.Physics.Collision.Narrowphase;
using SoftyEngine.Physics.Joints;

namespace SoftyEngine.Physics.Collision;

/// <summary>
/// Finds and resolves contacts between every kind of body: a spatial-hash broadphase picks nearby pairs and
/// each pair goes to the collider for its combination of body types. Repeated a few times per step so stacks
/// settle (<see cref="PhysicsSettings.CollisionIterations"/>).
/// </summary>
internal sealed class CollisionPipeline
{
    private const float CellSize = 160f;
    private const float BoundsMargin = 4f;

    private readonly PhysicsSettings _settings;
    private readonly SpatialHashGrid<PhysicsBody> _grid = new(CellSize);
    private readonly HashSet<PhysicsBody> _candidates = new();
    private readonly HashSet<(PhysicsBody, PhysicsBody)> _jointedPairs = new();

    private readonly SoftSoftCollider _softSoft;
    private readonly RigidSoftCollider _rigidSoft;
    private readonly RigidRigidCollider _rigidRigid;
    private readonly WorldBoundsCollider _worldBounds;

    public CollisionPipeline(PhysicsSettings settings)
    {
        _settings = settings;
        var solver = new ContactSolver(settings);
        _softSoft = new SoftSoftCollider(solver);
        _rigidSoft = new RigidSoftCollider(solver);
        _rigidRigid = new RigidRigidCollider(solver);
        _worldBounds = new WorldBoundsCollider(solver, settings);
    }

    public void Step(Scene scene, float dt)
    {
        var bodies = scene.GetComponents<PhysicsBody>();
        CollectJointedPairs(scene);

        // Broadphase: bucket every body by its bounding box so only nearby pairs are tested.
        _grid.Clear();
        for (int i = 0; i < bodies.Count; i++)
        {
            var body = bodies[i];
            body.CollisionIndex = i;
            body.UpdateBounds(BoundsMargin);
            _grid.Insert(body, body.Bounds);
        }

        for (int iteration = 0; iteration < _settings.CollisionIterations; iteration++)
        {
            foreach (var bodyA in bodies)
            {
                _candidates.Clear();
                _grid.Query(bodyA.Bounds, _candidates);
                foreach (var bodyB in _candidates)
                {
                    if (bodyB.CollisionIndex <= bodyA.CollisionIndex) continue; // each pair once
                    if (!bodyA.Bounds.Intersects(bodyB.Bounds)) continue;
                    if (_jointedPairs.Contains((bodyA, bodyB))) continue;
                    Collide(bodyA, bodyB, dt);
                }

                if (bodyA is RigidBody rigid)
                    _worldBounds.Collide(rigid);
            }
        }
    }

    /// <summary>Bodies linked by a joint don't collide with each other unless the joint asks for it.</summary>
    private void CollectJointedPairs(Scene scene)
    {
        _jointedPairs.Clear();
        foreach (var joint in scene.GetComponents<DistanceJoint>())
        {
            if (joint.CollideConnected || joint.AnchorA.Body is not { } a || joint.AnchorB.Body is not { } b) continue;
            _jointedPairs.Add((a, b));
            _jointedPairs.Add((b, a));
        }
    }

    private void Collide(PhysicsBody a, PhysicsBody b, float dt)
    {
        switch (a, b)
        {
            case (SoftBody softA, SoftBody softB):
                _softSoft.Collide(softA, softB, dt);
                break;
            case (RigidBody rigidA, RigidBody rigidB):
                _rigidRigid.Collide(rigidA, rigidB);
                break;
            case (RigidBody rigid, SoftBody soft):
                _rigidSoft.Collide(rigid, soft, dt);
                break;
            case (SoftBody soft, RigidBody rigid):
                _rigidSoft.Collide(rigid, soft, dt);
                break;
        }
    }
}
