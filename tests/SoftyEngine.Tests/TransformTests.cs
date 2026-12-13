namespace SoftyEngine.Tests;

public class TransformTests
{
    private static (Entity entity, Transform transform) Spawn(TestWorld world, float x, float y)
    {
        var entity = world.Scene.CreateEntity();
        return (entity, entity.Add(new Transform(new Vector2f(x, y))));
    }

    private static void AssertNear(Vector2f expected, Vector2f actual, float tolerance = 0.01f)
    {
        Assert.True(MathF.Abs(expected.X - actual.X) < tolerance && MathF.Abs(expected.Y - actual.Y) < tolerance,
            $"expected ({expected.X}, {expected.Y}) but was ({actual.X}, {actual.Y})");
    }

    [Fact]
    public void SetParent_KeepsWorldPosition_AndStoresLocalOffset()
    {
        var world = new TestWorld();
        var (_, parent) = Spawn(world, 100, 100);
        var (_, child) = Spawn(world, 150, 100);

        child.SetParent(parent);

        AssertNear(new Vector2f(50, 0), child.Position);
        AssertNear(new Vector2f(150, 100), child.GlobalPosition);
        Assert.Contains(child, parent.Children);
    }

    [Fact]
    public void Children_FollowParentRotation_ThroughSeveralLevels()
    {
        var world = new TestWorld();
        var (_, parent) = Spawn(world, 100, 100);
        var (_, child) = Spawn(world, 150, 100);
        var (_, grandChild) = Spawn(world, 150, 120);
        child.SetParent(parent);
        grandChild.SetParent(child);

        parent.Rotation = MathF.PI / 2;

        AssertNear(new Vector2f(100, 150), child.GlobalPosition);
        AssertNear(new Vector2f(80, 150), grandChild.GlobalPosition);
        Assert.Equal(MathF.PI / 2, grandChild.GlobalRotation, 0.0001f);
    }

    [Fact]
    public void SettingGlobalPosition_ConvertsToLocal()
    {
        var world = new TestWorld();
        var (_, parent) = Spawn(world, 100, 100);
        var (_, child) = Spawn(world, 0, 0);
        child.SetParent(parent);
        parent.Rotation = 1.1f;

        child.GlobalPosition = new Vector2f(-30, 45);
        child.GlobalRotation = 0.25f;

        AssertNear(new Vector2f(-30, 45), child.GlobalPosition);
        Assert.Equal(0.25f, child.GlobalRotation, 0.0001f);
        AssertNear(new Vector2f(-30, 45), parent.TransformPoint(parent.InverseTransformPoint(new Vector2f(-30, 45))));
    }

    [Fact]
    public void ParentingToADescendant_IsRejected()
    {
        var world = new TestWorld();
        var (_, a) = Spawn(world, 0, 0);
        var (_, b) = Spawn(world, 0, 0);
        b.SetParent(a);

        Assert.Throws<InvalidOperationException>(() => a.SetParent(b));
        Assert.Throws<InvalidOperationException>(() => a.SetParent(a));
    }

    [Fact]
    public void DestroyingAParent_DestroysItsDescendants()
    {
        var world = new TestWorld();
        var (parentEntity, parent) = Spawn(world, 0, 0);
        var (_, child) = Spawn(world, 10, 0);
        var (_, grandChild) = Spawn(world, 20, 0);
        var (_, unrelated) = Spawn(world, 30, 0);
        child.SetParent(parent);
        grandChild.SetParent(child);

        world.Scene.Destroy(parentEntity);

        Assert.Equal(1, world.Scene.Entities.Count);
        Assert.True(grandChild.IsDestroyed);
        Assert.False(unrelated.IsDestroyed);
    }

    [Fact]
    public void DetachingAChild_KeepsItWhereItIs()
    {
        var world = new TestWorld();
        var (_, parent) = Spawn(world, 100, 100);
        var (_, child) = Spawn(world, 130, 100);
        child.SetParent(parent);
        parent.Rotation = MathF.PI;

        child.SetParent(null);

        AssertNear(new Vector2f(70, 100), child.Position);
        Assert.Null(child.Parent);
        Assert.Empty(parent.Children);
    }
}
