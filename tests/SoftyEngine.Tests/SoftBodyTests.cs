namespace SoftyEngine.Tests;

public class SoftBodyTests
{
    [Theory]
    [InlineData(BodyShape.Circle)]
    [InlineData(BodyShape.Square)]
    [InlineData(BodyShape.Triangle)]
    [InlineData(BodyShape.Polygon)]
    public void ViolentHitOnOneVertex_BodyRecoversItsShape(BodyShape type)
    {
        var world = new TestWorld();
        var body = world.Soft(600, 500, type);
        float restArea = Geo.SignedArea(body.Outline());

        world.Run(4, step =>
        {
            if (step == 30) body.Points[0].Velocity += new Vector2f(-2500, -1500);
        });

        float ratio = Geo.SignedArea(body.Outline()) / restArea;
        Assert.InRange(ratio, 0.9f, 1.1f);
    }

    [Fact]
    public void ShapeMatching_FixesTheTriangleThatSpringsAloneLeaveDeformed()
    {
        float AreaRatioAfterHit(float shapeStiffness)
        {
            var world = new TestWorld();
            var body = world.Soft(600, 500, BodyShape.Triangle);
            body.ShapeStiffness = shapeStiffness;
            float rest = Geo.SignedArea(body.Outline());
            world.Run(4, step =>
            {
                if (step == 30) body.Points[0].Velocity += new Vector2f(-2500, -1500);
            });
            return Geo.SignedArea(body.Outline()) / rest;
        }

        float springsOnly = AreaRatioAfterHit(0);
        float withShapeMatching = AreaRatioAfterHit(40);

        Assert.True(MathF.Abs(1 - withShapeMatching) < MathF.Abs(1 - springsOnly),
            $"springs only: {springsOnly:F2}, with shape matching: {withShapeMatching:F2}");
        Assert.InRange(withShapeMatching, 0.95f, 1.05f);
    }

    [Fact]
    public void Angle_TracksRotationOfThePoints()
    {
        var world = new TestWorld();
        var body = world.Soft(600, 400, BodyShape.Square);
        var centre = body.Position;
        const float turn = 0.6f;
        float cos = MathF.Cos(turn), sin = MathF.Sin(turn);

        foreach (var p in body.Points)
        {
            var r = p.Position - centre;
            p.Position = centre + new Vector2f(r.X * cos - r.Y * sin, r.X * sin + r.Y * cos);
        }

        Assert.Equal(turn, body.UpdateAngle(), 0.001f);
    }

    [Fact]
    public void ContainsPoint_UsesTheOutline()
    {
        var world = new TestWorld();
        var body = world.Soft(600, 400, BodyShape.Square);

        Assert.True(body.ContainsPoint(new Vector2f(600, 400)));
        Assert.False(body.ContainsPoint(new Vector2f(700, 400)));
    }
}
