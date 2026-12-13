namespace SoftyEngine.Tests;

public class RigidBodyTests
{
    [Fact]
    public void Square_HasTextbookMassProperties()
    {
        var world = new TestWorld();
        var box = world.Rigid(600, 400, BodyShape.Square);

        float side = box.Size;
        Assert.Equal(side * side, box.Area, 0.1f);
        // Solid square about its centre: I = m * s² / 6
        Assert.Equal(box.Mass * side * side / 6f, box.Inertia, 0.1f);
    }

    [Theory]
    [InlineData(BodyShape.Circle)]
    [InlineData(BodyShape.Square)]
    [InlineData(BodyShape.Triangle)]
    [InlineData(BodyShape.Polygon)]
    public void EveryShape_HasPositiveFiniteMassAndInertia(BodyShape type)
    {
        // Regression: the polygon's inertia used to be NaN.
        var world = new TestWorld();
        var body = world.Rigid(600, 400, type);

        Assert.True(float.IsFinite(body.Mass) && body.Mass > 0);
        Assert.True(float.IsFinite(body.Inertia) && body.Inertia > 0);
    }

    [Fact]
    public void TiltedBox_TipsOverAndRestsFlat()
    {
        var world = new TestWorld();
        var box = world.Rigid(600, 300, BodyShape.Square);
        box.Angle = 0.5f; // lands on a corner
        float maxSpin = 0;

        world.Run(6, _ => maxSpin = MathF.Max(maxSpin, MathF.Abs(box.AngularVelocity)));

        Assert.True(maxSpin > 1f, "the corner impact should make it spin");
        Assert.True(Geo.AngleFromFlatDegrees(box.Angle) < 2f, $"angle {box.Angle * 180 / MathF.PI:F1}° is not flat");
        Assert.Equal(TestWorld.Height - box.Size / 2, box.Position.Y, 0.5f);
        Assert.True(MathF.Abs(box.AngularVelocity) < 0.1f);
    }

    [Fact]
    public void CircleThrownAlongTheFloor_RollsWithoutSlipping()
    {
        var world = new TestWorld();
        var ball = world.Rigid(200, TestWorld.Height - 61, BodyShape.Circle);
        ball.Velocity = new Vector2f(300, 0);

        world.Run(1);

        // Friction turns sliding into rolling: angular speed * radius == linear speed.
        Assert.True(ball.Velocity.X > 50);
        Assert.Equal(ball.Velocity.X, ball.AngularVelocity * ball.Radius, 0.5f);
    }

    [Fact]
    public void ContainsPoint_FollowsRotation()
    {
        var world = new TestWorld();
        var box = world.Rigid(600, 400, BodyShape.Square);
        float half = box.Size / 2;
        var nearCorner = box.Position + new Vector2f(half - 2, half - 2);

        Assert.True(box.ContainsPoint(nearCorner));
        box.Angle = MathF.PI / 4; // the corners move away from the diagonal-free directions
        Assert.False(box.ContainsPoint(nearCorner));
        Assert.True(box.ContainsPoint(box.Position + new Vector2f(half * 1.3f, 0))); // a corner now points +X
    }

    [Fact]
    public void CircleCollision_TransfersMomentum()
    {
        var world = new TestWorld();
        world.Settings.Gravity = new Vector2f(0, 0);
        var a = world.Rigid(400, 400, BodyShape.Circle);
        var b = world.Rigid(600, 400, BodyShape.Circle);
        a.Velocity = new Vector2f(400, 0);
        float momentumBefore = a.Mass * a.Velocity.X;

        world.Run(1);

        Assert.True(b.Velocity.X > 100, "the hit ball should move");
        Assert.True(a.Velocity.X < b.Velocity.X, "they should separate after the hit");
        float momentumAfter = a.Mass * a.Velocity.X + b.Mass * b.Velocity.X;
        Assert.Equal(momentumBefore, momentumAfter, 0.5f);
    }
}
