namespace SoftyEngine.Tests;

public class JointTests
{
    [Fact]
    public void Pendulum_KeepsItsLength_SwingsAndRotatesTheBox()
    {
        var world = new TestWorld();
        var box = world.Rigid(800, 300, BodyShape.Square);
        var corner = box.Position + new Vector2f(box.Size / 2, -box.Size / 2);
        var joint = world.Join(JointAnchor.World(new Vector2f(600, 200)), JointAnchor.OnRigid(box, corner));
        float maxError = 0, minX = float.MaxValue, maxX = float.MinValue, minAngle = 0, maxAngle = 0;

        world.Run(10, _ =>
        {
            maxError = MathF.Max(maxError, MathF.Abs(joint.Length - joint.RestLength));
            minX = MathF.Min(minX, box.Position.X);
            maxX = MathF.Max(maxX, box.Position.X);
            minAngle = MathF.Min(minAngle, box.Angle);
            maxAngle = MathF.Max(maxAngle, box.Angle);
        });

        Assert.True(maxError < 0.05f, $"rod length drifted {maxError:F3}px");
        Assert.True(maxX - minX > 200, "it should swing");
        Assert.True(maxAngle - minAngle > 1f, "hanging from a corner must rotate the box");
    }

    [Fact]
    public void Chain_LinksKeepTheirLength()
    {
        var world = new TestWorld();
        var balls = Enumerable.Range(0, 4)
            .Select(i => world.Rigid(300 + i * 130, 150, BodyShape.Circle)).ToList();
        var joints = new List<DistanceJoint>
        {
            world.Join(JointAnchor.World(new Vector2f(200, 60)), JointAnchor.OnRigid(balls[0], balls[0].Position))
        };
        for (int i = 1; i < balls.Count; i++)
            joints.Add(world.Join(JointAnchor.OnRigid(balls[i - 1], balls[i - 1].Position),
                JointAnchor.OnRigid(balls[i], balls[i].Position)));
        float maxError = 0;

        world.Run(10, _ =>
        {
            foreach (var j in joints) maxError = MathF.Max(maxError, MathF.Abs(j.Length - j.RestLength));
        });

        Assert.True(maxError < 1f, $"a link stretched {maxError:F2}px");
    }

    [Fact]
    public void SoftBody_HangsFromAPinnedVertex()
    {
        var world = new TestWorld();
        var soft = world.Soft(600, 300, BodyShape.Circle);
        var top = soft.Points.OrderBy(p => p.Position.Y).First();
        var pin = top.Position - new Vector2f(0, 50);
        var joint = world.Join(JointAnchor.World(pin), JointAnchor.OnPoint(top));

        world.Run(6);

        Assert.True(MathF.Abs(joint.Length - joint.RestLength) < 0.5f);
        Assert.True(soft.Position.Y > pin.Y, "the body should hang below the pin");
        Assert.True(soft.Position.Y < TestWorld.Height - 150, "and not fall to the floor");
    }

    [Fact]
    public void DestroyingABody_RemovesItsJoints()
    {
        var world = new TestWorld();
        var a = world.Rigid(300, 200, BodyShape.Circle);
        var b = world.Rigid(450, 200, BodyShape.Circle);
        var c = world.Rigid(600, 200, BodyShape.Circle);
        world.Join(JointAnchor.OnRigid(a, a.Position), JointAnchor.OnRigid(b, b.Position)); // lives on a
        world.Join(JointAnchor.OnRigid(c, c.Position), JointAnchor.OnRigid(b, b.Position)); // lives on c

        world.Scene.Destroy(b.Entity);
        world.Step();

        Assert.Empty(world.Physics.Joints);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void JointedBodies_CollideOnlyWithCollideConnected(bool collideConnected)
    {
        var world = new TestWorld();
        world.Settings.Gravity = new Vector2f(0, 0);
        // Rod (90px) shorter than two radii (~120px): the circles overlap unless collisions push them apart.
        var a = world.Rigid(500, 400, BodyShape.Circle);
        var b = world.Rigid(590, 400, BodyShape.Circle);
        var joint = world.Join(JointAnchor.OnRigid(a, a.Position), JointAnchor.OnRigid(b, b.Position));
        joint.CollideConnected = collideConnected;
        // A soft link, so the collision push (if any) is still visible after the joint is solved.
        joint.Stiffness = 0.2f;

        world.Run(1);

        if (collideConnected)
            Assert.True(joint.Length > joint.RestLength + 2, "the collision should push the circles apart");
        else
            Assert.Equal(joint.RestLength, joint.Length, 0.1f);
    }
}
