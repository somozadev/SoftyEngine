namespace SoftyEngine.Tests;

public class CollisionTests
{
    /// <summary>Every body type dropped together, plus a push from the mouse: the old code ended in NaN.</summary>
    [Fact]
    public void MixedPile_StaysStable_InsideWindow_WithoutOverlaps()
    {
        var world = new TestWorld();
        var softs = new List<SoftBody>();
        var rigids = new List<RigidBody>();
        for (int i = 0; i < 8; i++)
            softs.Add(world.Soft(150 + (i % 4) * 280, 120 + (i / 4) * 230, (BodyShape)(i % 4)));
        for (int i = 0; i < 24; i++)
            rigids.Add(world.Rigid(80 + (i % 8) * 140, 380 + (i / 8) * 130, (BodyShape)(i % 4)));

        world.Run(15, step =>
        {
            if (step == 300)
                world.Physics.ApplyRadialPush(new Vector2f(600, 750), 1500f, 300f);
        });

        foreach (var p in softs.SelectMany(b => b.Points))
            Assert.False(float.IsNaN(p.Position.X + p.Position.Y + p.Velocity.X + p.Velocity.Y));
        foreach (var r in rigids)
            Assert.False(float.IsNaN(r.Position.X + r.Position.Y + r.Velocity.X + r.Velocity.Y + r.AngularVelocity));

        foreach (var soft in softs)
        foreach (var p in soft.Points)
            AssertInsideWindow(p.Position);

        foreach (var rigid in rigids)
        {
            if (rigid.IsCircle)
            {
                AssertInsideWindow(rigid.Position + new Vector2f(rigid.Radius, rigid.Radius), margin: 2);
                AssertInsideWindow(rigid.Position - new Vector2f(rigid.Radius, rigid.Radius), margin: 2);
            }
            else
            {
                foreach (var v in rigid.Outline()) AssertInsideWindow(v, margin: 2);
            }
        }

        const float tolerance = 3f; // px: resting contacts in a tight pile
        foreach (var a in softs)
        foreach (var b in softs.Where(b => b != a))
        foreach (var p in a.Points)
            Assert.True(Geo.Penetration(p.Position, b.Outline()) < tolerance, "soft vertex inside another soft body");

        foreach (var rigid in rigids)
        foreach (var soft in softs)
        foreach (var p in soft.Points)
        {
            float depth = rigid.IsCircle
                ? rigid.Radius - Vector2Utils.Distance(rigid.Position, p.Position)
                : Geo.Penetration(p.Position, rigid.Outline());
            Assert.True(depth < tolerance, $"soft vertex {depth:F2}px inside a rigid {rigid.Shape}");
        }

        for (int i = 0; i < rigids.Count; i++)
        for (int j = 0; j < rigids.Count; j++)
        {
            if (i == j) continue;
            var a = rigids[i];
            var b = rigids[j];
            float depth = 0;
            if (a.IsCircle && b.IsCircle)
                depth = a.Radius + b.Radius - Vector2Utils.Distance(a.Position, b.Position);
            else if (!a.IsCircle && !b.IsCircle)
                depth = a.Outline().Max(v => Geo.Penetration(v, b.Outline()));
            Assert.True(depth < tolerance, $"rigid {a.Shape} overlaps rigid {b.Shape} by {depth:F2}px");
        }
    }

    public static TheoryData<BodyShape, BodyShape> AllRigidSoftPairs()
    {
        var data = new TheoryData<BodyShape, BodyShape>();
        foreach (var rigid in Enum.GetValues<BodyShape>())
        foreach (var soft in Enum.GetValues<BodyShape>())
            data.Add(rigid, soft);
        return data;
    }

    /// <summary>A rigid body dropped on a soft one never sinks into it (it may slide off a slope, that's fine).</summary>
    [Theory]
    [MemberData(nameof(AllRigidSoftPairs))]
    public void RigidBodyDroppedOnSoftBody_NeverSinksIntoIt(BodyShape rigidType, BodyShape softType)
    {
        var world = new TestWorld();
        var soft = world.Soft(600, 700, softType);
        var rigid = world.Rigid(600, 450, rigidType);
        float worst = 0;

        world.Run(4, _ =>
        {
            var outline = soft.Outline();
            if (rigid.IsCircle)
                worst = MathF.Max(worst, Geo.Inside(rigid.Position, outline)
                    ? rigid.Radius + Geo.DistanceToOutline(rigid.Position, outline)
                    : rigid.Radius - Geo.DistanceToOutline(rigid.Position, outline));
            else
                foreach (var v in rigid.Outline())
                    worst = MathF.Max(worst, Geo.Penetration(v, outline));
        });

        Assert.True(worst < 6f, $"sank {worst:F1}px into the soft body");
    }

    [Theory]
    [InlineData(BodyShape.Square)]
    [InlineData(BodyShape.Circle)]
    public void RigidBody_RestsOnTopOfASoftBox(BodyShape rigidType)
    {
        var world = new TestWorld();
        var soft = world.Soft(600, 700, BodyShape.Square);
        var rigid = world.Rigid(600, 450, rigidType);

        world.Run(4);

        float softTop = soft.Points.Min(p => p.Position.Y);
        Assert.True(rigid.Position.Y < softTop, $"rigid centre y={rigid.Position.Y:F0} below soft top y={softTop:F0}");
    }

    /// <summary>
    /// Regression: two identical soft boxes dropped at the same x (holding right click without moving the mouse)
    /// met corner on corner and merged into one.
    /// </summary>
    [Fact]
    public void AlignedSoftBoxes_Stack()
    {
        var world = new TestWorld();
        var bottom = world.Soft(600, 700, BodyShape.Square);
        var top = world.Soft(600, 450, BodyShape.Square);

        world.Run(6);

        Assert.True(bottom.Position.Y - top.Position.Y > 60, "the top box should rest on the bottom one");
        Assert.All(top.Points, p => Assert.False(bottom.ContainsPoint(p.Position)));
    }

    /// <summary>Two soft bodies dropped on each other may stack or slide off, but must never end up merged.</summary>
    [Theory]
    [InlineData(BodyShape.Circle)]
    [InlineData(BodyShape.Square)]
    [InlineData(BodyShape.Triangle)]
    [InlineData(BodyShape.Polygon)]
    public void SoftBodiesDroppedOnEachOther_NeverMerge(BodyShape type)
    {
        foreach (var offset in new[] { 0f, 0.5f, 5f, 20f })
        {
            var world = new TestWorld();
            var bottom = world.Soft(600, 700, type);
            var top = world.Soft(600 + offset, 450, type);

            world.Run(6);

            float separation = Vector2Utils.Distance(top.Position, bottom.Position);
            Assert.True(separation > 60, $"offset {offset}: centres only {separation:F0}px apart (merged)");
        }
    }

    [Fact]
    public void MousePush_MovesEveryVertexInRange()
    {
        // Regression: it used to push only the first point mass of each entity.
        var world = new TestWorld();
        var soft = world.Soft(600, 400, BodyShape.Circle);

        world.Physics.ApplyRadialPush(soft.Position, 500f, 300f);

        Assert.All(soft.Points, p => Assert.True(Vector2Utils.Magnitude(p.Velocity) > 1f));
    }

    private static void AssertInsideWindow(Vector2f p, float margin = 1)
    {
        Assert.InRange(p.X, -margin, TestWorld.Width + margin);
        Assert.InRange(p.Y, -margin, TestWorld.Height + margin);
    }
}
