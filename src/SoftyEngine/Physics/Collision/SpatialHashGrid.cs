using SFML.System;
using SoftyEngine.Maths;

namespace SoftyEngine.Physics.Collision;

/// <summary>
/// Uniform grid that buckets items by the cells their bounding box covers, so the collision system only tests
/// pairs of bodies that are near each other instead of every body against every other one.
/// </summary>
public sealed class SpatialHashGrid<T> where T : notnull
{
    private readonly Dictionary<Vector2i, List<T>> _cells = new();
    private readonly Stack<List<T>> _pool = new();
    private readonly float _cellSize;

    public SpatialHashGrid(float cellSize)
    {
        _cellSize = cellSize;
    }

    public void Clear()
    {
        foreach (var list in _cells.Values)
        {
            list.Clear();
            _pool.Push(list);
        }

        _cells.Clear();
    }

    public void Insert(T item, BoundingBox bounds)
    {
        Vector2i minCell = WorldToGrid(bounds.Min);
        Vector2i maxCell = WorldToGrid(bounds.Max);

        for (int x = minCell.X; x <= maxCell.X; x++)
        {
            for (int y = minCell.Y; y <= maxCell.Y; y++)
            {
                Vector2i cell = new Vector2i(x, y);
                if (!_cells.TryGetValue(cell, out var items))
                {
                    items = _pool.Count > 0 ? _pool.Pop() : new List<T>();
                    _cells[cell] = items;
                }

                items.Add(item);
            }
        }
    }

    /// <summary>Adds to <paramref name="results"/> every item sharing a cell with <paramref name="bounds"/>
    /// (a set, because an item spanning several cells would otherwise be returned several times).</summary>
    public void Query(BoundingBox bounds, HashSet<T> results)
    {
        Vector2i minCell = WorldToGrid(bounds.Min);
        Vector2i maxCell = WorldToGrid(bounds.Max);

        for (int x = minCell.X; x <= maxCell.X; x++)
        {
            for (int y = minCell.Y; y <= maxCell.Y; y++)
            {
                if (_cells.TryGetValue(new Vector2i(x, y), out var items))
                    results.UnionWith(items);
            }
        }
    }

    // Floor (not a cast) so negative coordinates map to the right cell.
    private Vector2i WorldToGrid(Vector2f position)
    {
        return new Vector2i((int)MathF.Floor(position.X / _cellSize), (int)MathF.Floor(position.Y / _cellSize));
    }
}
