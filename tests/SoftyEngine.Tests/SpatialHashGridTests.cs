namespace SoftyEngine.Tests;

public class SpatialHashGridTests
{
    [Fact]
    public void Query_ReturnsNearbyItemsOnce_EvenWhenTheySpanSeveralCells()
    {
        var grid = new SpatialHashGrid<string>(100);
        grid.Insert("big", new BoundingBox(new Vector2f(0, 0), new Vector2f(350, 350))); // 4x4 cells
        grid.Insert("far", new BoundingBox(new Vector2f(900, 900), new Vector2f(910, 910)));

        var results = new HashSet<string>();
        grid.Query(new BoundingBox(new Vector2f(50, 50), new Vector2f(300, 300)), results);

        Assert.Equal(new[] { "big" }, results);
    }

    [Fact]
    public void NegativeCoordinates_MapToTheirOwnCells()
    {
        // Regression: (int) truncation put -50 and +50 in the same cell.
        var grid = new SpatialHashGrid<string>(100);
        grid.Insert("left", new BoundingBox(new Vector2f(-60, 0), new Vector2f(-50, 10)));

        var results = new HashSet<string>();
        grid.Query(new BoundingBox(new Vector2f(40, 0), new Vector2f(50, 10)), results);

        Assert.Empty(results);
    }

    [Fact]
    public void Clear_RemovesEverything()
    {
        var grid = new SpatialHashGrid<string>(100);
        grid.Insert("a", new BoundingBox(new Vector2f(0, 0), new Vector2f(10, 10)));
        grid.Clear();

        var results = new HashSet<string>();
        grid.Query(new BoundingBox(new Vector2f(0, 0), new Vector2f(10, 10)), results);

        Assert.Empty(results);
    }
}
